namespace MCPServer.Contracts.Config;

/// <summary>
/// Configuration for connecting to MCP servers as a client.
/// </summary>
public class MCPClientConfig
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "MCPClient";

    /// <summary>
    /// Client information sent to MCP servers.
    /// </summary>
    public ClientInfoConfig ClientInfo { get; set; } = new();

    /// <summary>
    /// Dictionary of MCP server configurations keyed by server name.
    /// </summary>
    public Dictionary<string, MCPServerDefinition> Servers { get; set; } = new();
}

/// <summary>
/// Client information configuration.
/// </summary>
public class ClientInfoConfig
{
    /// <summary>
    /// Name of the MCP client.
    /// </summary>
    public string Name { get; set; } = "DotNet-MCPClient";

    /// <summary>
    /// Version of the MCP client.
    /// </summary>
    public string Version { get; set; } = "1.0.0";
}

/// <summary>
/// Configuration for a single MCP server connection.
/// </summary>
public class MCPServerDefinition
{
    /// <summary>
    /// Whether this MCP server is enabled.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The type of MCP server connection.
    /// </summary>
    public MCPServerType Type { get; set; } = MCPServerType.Stdio;

    /// <summary>
    /// For stdio servers: the command to execute (e.g., "npx", "node", "dotnet").
    /// </summary>
    public string Command { get; set; } = string.Empty;

    /// <summary>
    /// For stdio servers: command arguments.
    /// </summary>
    public List<string> Args { get; set; } = [];

    /// <summary>
    /// Environment variables to set for the MCP server process.
    /// </summary>
    public Dictionary<string, string> Env { get; set; } = new();

    /// <summary>
    /// For SSE/HTTP servers: the server URL.
    /// </summary>
    public string? Url { get; set; }

    /// <summary>
    /// Working directory for the MCP server process.
    /// </summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>
    /// Timeout in seconds for server startup.
    /// </summary>
    public int StartupTimeoutSeconds { get; set; } = 30;

    /// <summary>
    /// Description of what this MCP server provides.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Authentication configuration for HTTP/SSE-based MCP servers.
    /// </summary>
    public MCPServerAuthConfig? Auth { get; set; }

    /// <summary>
    /// Gets whether this server requires authentication.
    /// </summary>
    public bool RequiresAuth => Auth?.IsConfigured ?? false;

    /// <summary>
    /// Gets whether this is a remote (HTTP/SSE) server.
    /// </summary>
    public bool IsRemoteServer => Type is MCPServerType.Http or MCPServerType.Sse;
}

/// <summary>
/// MCP server connection types.
/// </summary>
public enum MCPServerType
{
    /// <summary>
    /// Standard I/O transport (for local process-based servers).
    /// </summary>
    Stdio,

    /// <summary>
    /// HTTP transport (for remote servers).
    /// </summary>
    Http,

    /// <summary>
    /// Server-Sent Events transport (for streaming).
    /// </summary>
    Sse
}

/// <summary>
/// Authentication configuration for MCP servers.
/// </summary>
public class MCPServerAuthConfig
{
    /// <summary>
    /// Authentication type.
    /// </summary>
    public MCPServerAuthType Type { get; set; } = MCPServerAuthType.None;

    /// <summary>
    /// Bearer token for token-based auth.
    /// </summary>
    public string? Token { get; set; }

    /// <summary>
    /// API key for key-based auth.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    /// API key header name (default: X-API-Key).
    /// </summary>
    public string ApiKeyHeader { get; set; } = "X-API-Key";

    /// <summary>
    /// Gets whether authentication is configured.
    /// </summary>
    public bool IsConfigured => Type != MCPServerAuthType.None &&
        (Type == MCPServerAuthType.Bearer && !string.IsNullOrEmpty(Token) ||
         Type == MCPServerAuthType.ApiKey && !string.IsNullOrEmpty(ApiKey));
}

/// <summary>
/// MCP server authentication types.
/// </summary>
public enum MCPServerAuthType
{
    /// <summary>
    /// No authentication.
    /// </summary>
    None,

    /// <summary>
    /// Bearer token authentication.
    /// </summary>
    Bearer,

    /// <summary>
    /// API key authentication.
    /// </summary>
    ApiKey
}
