using MCPServer.Contracts.Config;
using MCPServer.Extensions;
using System.Diagnostics;

namespace MCPServer;

public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Bind configuration
        var config = builder.Configuration
            .GetSection(MCPServerConfig.SectionName)
            .Get<MCPServerConfig>() ?? new MCPServerConfig();

        // Register configuration as a service
        builder.Services.Configure<MCPServerConfig>(
            builder.Configuration.GetSection(MCPServerConfig.SectionName));

        // Add MCP Server services
        builder.Services.AddMcpServerServices(config);

        // Add Authentication (optional based on config)
        if (config.Security.RequireAuthentication && config.AzureEntra.IsConfigured)
        {
            builder.Services.AddMcpAuthentication(config, builder.Configuration);
        }

        // Add Rate Limiting
        if (config.RateLimit.Enabled)
        {
            builder.Services.AddMcpRateLimiting(config);
        }

        // Add Swagger for API documentation
        builder.Services.AddMcpSwagger(config);

        // Add CORS
        builder.Services.AddMcpCors(config);

        // Build the application
        var app = builder.Build();

        // Configure middleware pipeline
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/swagger/v1/swagger.json", "MCP Server API v1");
            });
        }

        // Security middleware
        if (config.Security.EnableHsts && !app.Environment.IsDevelopment())
        {
            app.UseHsts();
        }

        if (config.Security.EnableHttpsRedirection)
        {
            app.UseHttpsRedirection();
        }

        // CORS
        app.UseCors("MCPServerCors");

        // Security headers
        app.UseSecurityHeaders();

        // Authentication & Authorization
        if (config.Security.RequireAuthentication && config.AzureEntra.IsConfigured)
        {
            app.UseAuthentication();
            app.UseAuthorization();
        }

        // Rate limiting
        if (config.RateLimit.Enabled)
        {
            app.UseRateLimiter();
        }

        // Map MCP endpoints
        var mcpEndpoints = app.MapMcp();

        if (config.Security.RequireAuthentication && config.AzureEntra.IsConfigured)
        {
            mcpEndpoints.RequireAuthorization();
        }

        if (config.RateLimit.Enabled)
        {
            mcpEndpoints.RequireRateLimiting("MCPServerRateLimit");
        }

        // Health check endpoint
        app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }))
            .WithName("HealthCheck")
            .WithOpenApi();

        // Open Swagger in browser when server starts (Development only)
        if (app.Environment.IsDevelopment())
        {
            app.Lifetime.ApplicationStarted.Register(() =>
            {
                var url = "http://localhost:5000/swagger";
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = url,
                        UseShellExecute = true
                    });
                }
                catch
                {
                    // Ignore if browser can't be opened
                }
            });
        }

        app.Run();
    }
}
