using Ardalis.GuardClauses;
using MCPServer.Contracts.Config;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModelContextProtocol;
using ModelContextProtocol.Client;

namespace MCPServer.Client.Services;

/// <summary>
/// Provides AI tools from MCP (Model Context Protocol) servers.
/// Manages MCP client connections and converts MCP tools to AITools.
/// </summary>
public class McpToolProvider : IDisposable
{
    #region Variables

    private readonly ILogger<McpToolProvider> _logger;
    private readonly MCPClientConfig _config;
    private readonly Dictionary<string, McpClient> _clients = new();
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private bool _initialized;
    private bool _disposed;

    #endregion

    #region Constructor

    /// <summary>
    /// Initializes a new instance of McpToolProvider.
    /// </summary>
    public McpToolProvider(
        ILogger<McpToolProvider> logger,
        IOptions<MCPClientConfig> config)
    {
        Guard.Against.Null(logger, nameof(logger));
        Guard.Against.Null(config, nameof(config));

        _logger = logger;
        _config = config.Value;
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Gets AITools from the specified MCP server.
    /// </summary>
    /// <param name="serverName">The MCP server name.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>List of AITools from the MCP server.</returns>
    public async Task<IList<AITool>> GetToolsAsync(
        string serverName,
        CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrWhiteSpace(serverName, nameof(serverName));

        await EnsureInitializedAsync(cancellationToken);

        if (!_clients.TryGetValue(serverName, out var client))
        {
            _logger.LogDebug("MCP server '{ServerName}' not found or not initialized", serverName);
            return new List<AITool>();
        }

        try
        {
            var toolsResult = await client.ListToolsAsync(cancellationToken: cancellationToken);
            var tools = toolsResult.ToList();

            _logger.LogDebug(
                "Retrieved {Count} tools from MCP server '{ServerName}'",
                tools.Count,
                serverName);

            return tools.Cast<AITool>().ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list tools from MCP server '{ServerName}'", serverName);
            return new List<AITool>();
        }
    }

    /// <summary>
    /// Gets all available AITools from all configured MCP servers.
    /// </summary>
    public async Task<Dictionary<string, IList<AITool>>> GetAllToolsAsync(
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        var result = new Dictionary<string, IList<AITool>>();

        foreach (var serverName in _clients.Keys)
        {
            var tools = await GetToolsAsync(serverName, cancellationToken);
            if (tools.Count > 0)
            {
                result[serverName] = tools;
            }
        }

        return result;
    }

    /// <summary>
    /// Checks if an MCP server is available and connected.
    /// </summary>
    public async Task<bool> IsServerAvailableAsync(
        string serverName,
        CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        return _clients.ContainsKey(serverName);
    }

    /// <summary>
    /// Gets prompts from the specified MCP server.
    /// </summary>
    public async Task<IList<object>> GetPromptsAsync(
        string serverName,
        CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrWhiteSpace(serverName, nameof(serverName));

        await EnsureInitializedAsync(cancellationToken);

        if (!_clients.TryGetValue(serverName, out var client))
        {
            return new List<object>();
        }

        try
        {
            var promptsResult = await client.ListPromptsAsync(cancellationToken: cancellationToken);
            return promptsResult.Cast<object>().ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list prompts from MCP server '{ServerName}'", serverName);
            return new List<object>();
        }
    }

    /// <summary>
    /// Gets resources from the specified MCP server.
    /// </summary>
    public async Task<IList<object>> GetResourcesAsync(
        string serverName,
        CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrWhiteSpace(serverName, nameof(serverName));

        await EnsureInitializedAsync(cancellationToken);

        if (!_clients.TryGetValue(serverName, out var client))
        {
            return new List<object>();
        }

        try
        {
            var resourcesResult = await client.ListResourcesAsync(cancellationToken: cancellationToken);
            return resourcesResult.Cast<object>().ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to list resources from MCP server '{ServerName}'", serverName);
            return new List<object>();
        }
    }

    /// <summary>
    /// Invokes a tool on the specified MCP server.
    /// </summary>
    /// <param name="serverName">The MCP server name.</param>
    /// <param name="toolName">The name of the tool to invoke.</param>
    /// <param name="arguments">The arguments to pass to the tool.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The result of the tool invocation.</returns>
    public async Task<string> InvokeToolAsync(
        string serverName,
        string toolName,
        Dictionary<string, object?> arguments,
        CancellationToken cancellationToken = default)
    {
        Guard.Against.NullOrWhiteSpace(serverName, nameof(serverName));
        Guard.Against.NullOrWhiteSpace(toolName, nameof(toolName));

        await EnsureInitializedAsync(cancellationToken);

        if (!_clients.TryGetValue(serverName, out var client))
        {
            throw new InvalidOperationException($"MCP server '{serverName}' not found or not initialized");
        }

        try
        {
            _logger.LogDebug(
                "Invoking tool '{ToolName}' on server '{ServerName}'",
                toolName,
                serverName);

            var result = await client.CallToolAsync(
                toolName,
                arguments,
                cancellationToken: cancellationToken);

            // Extract text content from the result
            if (result.Content.Count == 0)
            {
                return string.Empty;
            }

            // Get the first content block and extract its text
            var firstContent = result.Content[0];

            // Use reflection or ToString to get the text value
            var textProperty = firstContent.GetType().GetProperty("Text");
            if (textProperty != null)
            {
                return textProperty.GetValue(firstContent)?.ToString() ?? string.Empty;
            }

            return firstContent.ToString() ?? string.Empty;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to invoke tool '{ToolName}' on server '{ServerName}'",
                toolName,
                serverName);
            throw;
        }
    }

    #endregion

    #region Private Methods

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken)
    {
        if (_initialized)
            return;

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (_initialized)
                return;

            foreach (var (serverName, serverConfig) in _config.Servers)
            {
                if (!serverConfig.Enabled)
                {
                    _logger.LogInformation("MCP server '{ServerName}' is disabled", serverName);
                    continue;
                }

                try
                {
                    var client = await CreateClientAsync(serverName, serverConfig, cancellationToken);
                    if (client != null)
                    {
                        _clients[serverName] = client;
                        _logger.LogInformation(
                            "MCP server '{ServerName}' initialized successfully",
                            serverName);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Failed to initialize MCP server '{ServerName}'",
                        serverName);
                }
            }

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task<McpClient?> CreateClientAsync(
        string serverName,
        MCPServerDefinition config,
        CancellationToken cancellationToken)
    {
        _logger.LogDebug(
            "Creating MCP client for '{ServerName}' (Type: {Type})",
            serverName,
            config.Type);

        return config.Type switch
        {
            MCPServerType.Stdio => await CreateStdioClientAsync(serverName, config, cancellationToken),
            MCPServerType.Sse => await CreateSseClientAsync(serverName, config, cancellationToken),
            MCPServerType.Http => await CreateHttpClientAsync(serverName, config, cancellationToken),
            _ => throw new ArgumentException($"Unknown MCP server type: {config.Type}")
        };
    }

    private async Task<McpClient?> CreateStdioClientAsync(
        string serverName,
        MCPServerDefinition config,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(config.Command))
        {
            _logger.LogError("MCP server '{ServerName}' has no command configured", serverName);
            return null;
        }

        _logger.LogDebug(
            "Starting MCP server '{ServerName}': {Command} {Args}",
            serverName,
            config.Command,
            string.Join(" ", config.Args));

        try
        {
            var transportOptions = new StdioClientTransportOptions
            {
                Command = config.Command,
                Arguments = config.Args,
                WorkingDirectory = config.WorkingDirectory
            };

            if (config.Env.Count > 0)
            {
                transportOptions.EnvironmentVariables = new Dictionary<string, string?>();
                foreach (var (key, value) in config.Env)
                {
                    transportOptions.EnvironmentVariables[key] = value;
                }
            }

            var transport = new StdioClientTransport(transportOptions);

            var clientOptions = new McpClientOptions
            {
                ClientInfo = new()
                {
                    Name = _config.ClientInfo.Name,
                    Version = _config.ClientInfo.Version
                }
            };

            var client = await McpClient.CreateAsync(
                transport,
                clientOptions,
                cancellationToken: cancellationToken);

            return client;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to start MCP server '{ServerName}': {Command} {Args}",
                serverName,
                config.Command,
                string.Join(" ", config.Args));
            return null;
        }
    }

    private async Task<McpClient?> CreateSseClientAsync(
        string serverName,
        MCPServerDefinition config,
        CancellationToken cancellationToken)
    {
        // SSE transport uses the same HttpClientTransport
        return await CreateHttpClientAsync(serverName, config, cancellationToken);
    }

    private async Task<McpClient?> CreateHttpClientAsync(
        string serverName,
        MCPServerDefinition config,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(config.Url))
        {
            _logger.LogError("MCP server '{ServerName}' has no URL configured", serverName);
            return null;
        }

        // Retry logic for when server and client start simultaneously
        const int maxRetries = 10;
        const int retryDelayMs = 2000;

        for (var attempt = 1; attempt <= maxRetries; attempt++)
        {
            _logger.LogDebug(
                "Connecting to HTTP MCP server '{ServerName}' at {Url} (attempt {Attempt}/{MaxRetries})",
                serverName, config.Url, attempt, maxRetries);

            try
            {
                var httpClient = CreateHttpClient(config);
                var transportOptions = new HttpClientTransportOptions
                {
                    Endpoint = new Uri(config.Url)
                };

                var transport = new HttpClientTransport(transportOptions, httpClient);

                var clientOptions = new McpClientOptions
                {
                    ClientInfo = new()
                    {
                        Name = _config.ClientInfo.Name,
                        Version = _config.ClientInfo.Version
                    }
                };

                var client = await McpClient.CreateAsync(
                    transport,
                    clientOptions,
                    cancellationToken: cancellationToken);

                return client;
            }
            catch (HttpRequestException ex) when (attempt < maxRetries)
            {
                _logger.LogWarning(
                    "Connection attempt {Attempt} failed for '{ServerName}': {Message}. Retrying in {Delay}ms...",
                    attempt, serverName, ex.Message, retryDelayMs);
                await Task.Delay(retryDelayMs, cancellationToken);
            }
            catch (Exception ex) when (attempt < maxRetries &&
                (ex.Message.Contains("Connection refused") || ex.Message.Contains("actively refused")))
            {
                _logger.LogWarning(
                    "Server '{ServerName}' not ready (attempt {Attempt}). Waiting {Delay}ms...",
                    serverName, attempt, retryDelayMs);
                await Task.Delay(retryDelayMs, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to HTTP MCP server '{ServerName}' at {Url}", serverName, config.Url);
                return null;
            }
        }

        _logger.LogError("Failed to connect to HTTP MCP server '{ServerName}' after {MaxRetries} attempts", serverName, maxRetries);
        return null;
    }

    private HttpClient CreateHttpClient(MCPServerDefinition config)
    {
        var handler = new HttpClientHandler();

        // For development, allow self-signed certificates (for both direct HTTPS and HTTP->HTTPS redirects)
        if (config.Url?.Contains("localhost", StringComparison.OrdinalIgnoreCase) == true)
        {
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
        }

        var httpClient = new HttpClient(handler);

        // Add authorization header if configured
        if (config.Auth is { Type: MCPServerAuthType.Bearer } && !string.IsNullOrEmpty(config.Auth.Token))
        {
            httpClient.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", config.Auth.Token);
        }
        else if (config.Auth is { Type: MCPServerAuthType.ApiKey } && !string.IsNullOrEmpty(config.Auth.ApiKey))
        {
            httpClient.DefaultRequestHeaders.Add(config.Auth.ApiKeyHeader, config.Auth.ApiKey);
        }

        return httpClient;
    }

    #endregion

    #region IDisposable

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        foreach (var (serverName, client) in _clients)
        {
            try
            {
                client.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(5));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error disposing MCP client '{ServerName}'", serverName);
            }
        }

        _clients.Clear();
        _initLock.Dispose();

        GC.SuppressFinalize(this);
    }

    #endregion
}
