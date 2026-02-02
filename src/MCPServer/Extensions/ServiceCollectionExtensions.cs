using MCPServer.Contracts.Config;
using MCPServer.Tools;
using MCPServer.Prompts;
using MCPServer.Resources;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.AI;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using ModelContextProtocol;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.AspNetCore.Authentication;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.Security.Claims;
using System.Threading.RateLimiting;

namespace MCPServer.Extensions;

/// <summary>
/// Extension methods for configuring MCP Server services.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds MCP Server services to the service collection.
    /// </summary>
    public static IServiceCollection AddMcpServerServices(
        this IServiceCollection services,
        MCPServerConfig config)
    {
        // Resource subscriptions tracking
        var subscriptions = new HashSet<string>();
        services.AddSingleton(subscriptions);

        // Configure the MCP server
        services
            .AddMcpServer(options => ConfigureMcpServer(options, config))
            .WithHttpTransport()
            .WithToolsFromAssembly()       // Load tools from this assembly
            .WithPromptsFromAssembly()     // Load prompts from this assembly
            .WithResourcesFromAssembly()   // Load resources from this assembly
            .WithSubscribeToResourcesHandler(CreateSubscribeHandler(subscriptions))
            .WithUnsubscribeFromResourcesHandler(CreateUnsubscribeHandler(subscriptions))
            .WithCompleteHandler(CreateCompleteHandler())
            .WithSetLoggingLevelHandler(CreateLoggingLevelHandler());

        return services;
    }

    /// <summary>
    /// Adds JWT authentication configured for Azure Entra ID.
    /// </summary>
    public static IServiceCollection AddMcpAuthentication(
        this IServiceCollection services,
        MCPServerConfig config,
        IConfiguration configuration)
    {
        var entra = config.AzureEntra;
        var entraAuthority = $"https://login.microsoftonline.com/{entra.TenantId}/v2.0";
        var entraAudience = $"api://{entra.ClientId}";

        services
            .AddAuthentication(options =>
            {
                options.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.Authority = entraAuthority;
                options.Audience = entraAudience;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = new[]
                    {
                        $"https://sts.windows.net/{entra.TenantId}/",
                        $"https://login.microsoftonline.com/{entra.TenantId}/v2.0"
                    },
                    ValidateAudience = true,
                    ValidAudience = entraAudience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    NameClaimType = "name",
                    RoleClaimType = "roles",
                    ClockSkew = TimeSpan.Zero
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        var name = context.Principal?.Identity?.Name ?? "unknown";
                        var email = context.Principal?.FindFirstValue("preferred_username") ?? "unknown";
                        Console.WriteLine($"Token validated for: {name} ({email})");
                        return Task.CompletedTask;
                    },
                    OnAuthenticationFailed = context =>
                    {
                        Console.WriteLine($"Authentication failed: {context.Exception.Message}");
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        Console.WriteLine("Challenging client to authenticate with Entra ID");
                        return Task.CompletedTask;
                    }
                };
            })
            .AddMcp(options =>
            {
                var serverUrl = GetServerUrl(configuration);
                options.ResourceMetadata = new()
                {
                    Resource = new Uri(serverUrl),
                    ScopesSupported = config.Security.ScopesSupported.ToList()
                };
            });

        services.AddAuthorization();

        return services;
    }

    /// <summary>
    /// Adds rate limiting for MCP endpoints.
    /// </summary>
    public static IServiceCollection AddMcpRateLimiting(
        this IServiceCollection services,
        MCPServerConfig config)
    {
        services.AddRateLimiter(options =>
        {
            options.AddFixedWindowLimiter("MCPServerRateLimit", limiterOptions =>
            {
                limiterOptions.PermitLimit = config.RateLimit.PermitLimit;
                limiterOptions.Window = TimeSpan.FromSeconds(config.RateLimit.WindowSeconds);
                limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                limiterOptions.QueueLimit = 2;
            });

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsync(
                    "Too many requests. Please try again later.",
                    cancellationToken);
            };
        });

        return services;
    }

    /// <summary>
    /// Adds Swagger/OpenAPI documentation.
    /// </summary>
    public static IServiceCollection AddMcpSwagger(
        this IServiceCollection services,
        MCPServerConfig config)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = config.ServerInfo.Name,
                Version = config.ServerInfo.Version,
                Description = config.ServerInfo.Instructions
            });

            if (config.Security.RequireAuthentication && config.AzureEntra.IsConfigured)
            {
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                options.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        Array.Empty<string>()
                    }
                });
            }
        });

        return services;
    }

    /// <summary>
    /// Adds CORS configuration.
    /// </summary>
    public static IServiceCollection AddMcpCors(
        this IServiceCollection services,
        MCPServerConfig config)
    {
        services.AddCors(options =>
        {
            options.AddPolicy("MCPServerCors", builder =>
            {
                if (!string.IsNullOrEmpty(config.Security.AllowedOrigins))
                {
                    var origins = config.Security.AllowedOrigins
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(o => o.Trim())
                        .ToArray();

                    builder.WithOrigins(origins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                        .AllowCredentials();
                }
                else
                {
                    builder.AllowAnyOrigin()
                        .AllowAnyHeader()
                        .AllowAnyMethod();
                }
            });
        });

        return services;
    }

    #region Private Methods

    private static void ConfigureMcpServer(McpServerOptions options, MCPServerConfig config)
    {
        options.ServerInfo = new()
        {
            Name = config.ServerInfo.Name,
            Version = config.ServerInfo.Version
        };
        options.ServerInstructions = config.ServerInfo.Instructions;
        options.InitializationTimeout = TimeSpan.FromSeconds(config.ServerInfo.InitializationTimeoutSeconds);
    }

    private static string GetServerUrl(IConfiguration configuration)
    {
        var kestrelUrl = configuration["Kestrel:Endpoints:Https:Url"]
            ?? configuration["Kestrel:Endpoints:Http:Url"]
            ?? "https://localhost:5001";
        return kestrelUrl.Replace("*", "localhost");
    }

    private static McpRequestHandler<SubscribeRequestParams, EmptyResult> CreateSubscribeHandler(
        HashSet<string> subscriptions)
    {
        return async (ctx, ct) =>
        {
            var uri = ctx.Params?.Uri;
            if (uri is not null)
            {
                if (!ValidateUri(uri))
                {
                    throw new ArgumentException("Resource URI contains invalid or unsafe characters.");
                }

                subscriptions.Add(uri);

                await ctx.Server.SampleAsync(
                    [
                        new ChatMessage(ChatRole.System, "You are a helpful MCP server"),
                        new ChatMessage(ChatRole.User, $"Resource {uri} subscription started")
                    ],
                    chatOptions: new ChatOptions
                    {
                        MaxOutputTokens = 100,
                        Temperature = 0.7f
                    },
                    cancellationToken: ct);
            }
            return new EmptyResult();
        };
    }

    private static McpRequestHandler<UnsubscribeRequestParams, EmptyResult> CreateUnsubscribeHandler(
        HashSet<string> subscriptions)
    {
        return (ctx, ct) =>
        {
            var uri = ctx.Params?.Uri;
            if (uri is not null)
            {
                if (!ValidateUri(uri))
                {
                    throw new ArgumentException("Resource URI contains invalid or unsafe characters.");
                }

                subscriptions.Remove(uri);
            }

            return new ValueTask<EmptyResult>(new EmptyResult());
        };
    }

    private static McpRequestHandler<CompleteRequestParams, CompleteResult> CreateCompleteHandler()
    {
        return (ctx, ct) =>
        {
            var completions = new Dictionary<string, IEnumerable<string>>
            {
                { "style", ["casual", "formal", "technical", "friendly"] },
                { "temperature", ["0", "0.5", "0.7", "1.0"] },
                { "resourceId", ["1", "2", "3", "4", "5"] }
            };

            if (ctx.Params is not { } @params)
            {
                throw new NotSupportedException("Params are required.");
            }

            var @ref = @params.Ref;
            var argument = @params.Argument;

            if (@ref is ResourceTemplateReference rtr)
            {
                var resourceId = rtr.Uri?.Split('/').Last();
                if (resourceId is null)
                {
                    return new ValueTask<CompleteResult>(new CompleteResult());
                }

                var values = completions["resourceId"]
                    .Where(id => id.StartsWith(argument.Value, StringComparison.OrdinalIgnoreCase));

                return new ValueTask<CompleteResult>(new CompleteResult
                {
                    Completion = new Completion { Values = [.. values], HasMore = false, Total = values.Count() }
                });
            }

            if (@ref is PromptReference)
            {
                if (!completions.TryGetValue(argument.Name, out var value))
                {
                    throw new NotSupportedException($"Unknown argument name: {argument.Name}");
                }

                var values = value.Where(v => v.StartsWith(argument.Value, StringComparison.OrdinalIgnoreCase));
                return new ValueTask<CompleteResult>(new CompleteResult
                {
                    Completion = new Completion { Values = [.. values], HasMore = false, Total = values.Count() }
                });
            }

            throw new NotSupportedException($"Unknown reference type: {@ref.Type}");
        };
    }

    private static McpRequestHandler<SetLevelRequestParams, EmptyResult> CreateLoggingLevelHandler()
    {
        return (ctx, ct) =>
        {
            var level = ctx.Params?.Level;
            if (level is null)
            {
                throw new McpException("Missing required argument 'level'");
            }

            ctx.Server.SendNotificationAsync(
                method: "notifications/message",
                parameters: new
                {
                    Level = "debug",
                    Logger = "mcp-server",
                    Data = $"Logging level set to {level}"
                },
                cancellationToken: ct);

            return new ValueTask<EmptyResult>(new EmptyResult());
        };
    }

    private static bool ValidateUri(string uri)
    {
        // Basic validation - no script injection or control characters
        if (string.IsNullOrEmpty(uri))
            return false;

        // Check for potentially dangerous patterns
        var dangerousPatterns = new[] { "<script", "javascript:", "data:", ".." };
        return !dangerousPatterns.Any(p => uri.Contains(p, StringComparison.OrdinalIgnoreCase));
    }

    #endregion
}
