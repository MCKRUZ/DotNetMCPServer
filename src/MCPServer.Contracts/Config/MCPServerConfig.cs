namespace MCPServer.Contracts.Config;

/// <summary>
/// Root configuration for the MCP Server application.
/// </summary>
public class MCPServerConfig
{
    /// <summary>
    /// Configuration section name in appsettings.json.
    /// </summary>
    public const string SectionName = "MCPServer";

    /// <summary>
    /// Server information displayed to clients.
    /// </summary>
    public ServerInfoConfig ServerInfo { get; set; } = new();

    /// <summary>
    /// Azure Entra ID configuration for JWT authentication.
    /// </summary>
    public EntraConfig AzureEntra { get; set; } = new();

    /// <summary>
    /// Rate limiting configuration.
    /// </summary>
    public RateLimitConfig RateLimit { get; set; } = new();

    /// <summary>
    /// Security configuration.
    /// </summary>
    public SecurityConfig Security { get; set; } = new();

    /// <summary>
    /// Tool configuration settings.
    /// </summary>
    public ToolsConfig Tools { get; set; } = new();
}

/// <summary>
/// MCP Server information configuration.
/// </summary>
public class ServerInfoConfig
{
    /// <summary>
    /// Name of the MCP server.
    /// </summary>
    public string Name { get; set; } = "DotNet-MCPServer";

    /// <summary>
    /// Version of the MCP server.
    /// </summary>
    public string Version { get; set; } = "1.0.0";

    /// <summary>
    /// Instructions for AI clients on how to use this server.
    /// </summary>
    public string Instructions { get; set; } = "This MCP server provides tools, prompts, and resources for AI agents.";

    /// <summary>
    /// Timeout in seconds for server initialization.
    /// </summary>
    public int InitializationTimeoutSeconds { get; set; } = 60;
}

/// <summary>
/// Azure Entra ID (Azure AD) configuration for authentication.
/// </summary>
public class EntraConfig
{
    /// <summary>
    /// Azure AD Tenant ID.
    /// </summary>
    public string? TenantId { get; set; }

    /// <summary>
    /// Azure AD Application (Client) ID.
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Azure AD Client Secret (for server-to-server auth).
    /// </summary>
    public string? ClientSecret { get; set; }

    /// <summary>
    /// Path to the certificate for certificate-based auth.
    /// </summary>
    public string? CertificatePath { get; set; }

    /// <summary>
    /// Gets whether authentication is configured.
    /// </summary>
    public bool IsConfigured => !string.IsNullOrEmpty(TenantId) && !string.IsNullOrEmpty(ClientId);
}

/// <summary>
/// Rate limiting configuration.
/// </summary>
public class RateLimitConfig
{
    /// <summary>
    /// Whether rate limiting is enabled.
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Maximum number of requests per window.
    /// </summary>
    public int PermitLimit { get; set; } = 100;

    /// <summary>
    /// Time window in seconds.
    /// </summary>
    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Security configuration.
/// </summary>
public class SecurityConfig
{
    /// <summary>
    /// Whether authentication is required.
    /// </summary>
    public bool RequireAuthentication { get; set; } = true;

    /// <summary>
    /// Whether to enable HTTPS redirection.
    /// </summary>
    public bool EnableHttpsRedirection { get; set; } = true;

    /// <summary>
    /// Whether to enable HSTS.
    /// </summary>
    public bool EnableHsts { get; set; } = true;

    /// <summary>
    /// Allowed CORS origins (comma-separated).
    /// </summary>
    public string? AllowedOrigins { get; set; }

    /// <summary>
    /// MCP scopes supported by this server.
    /// </summary>
    public string[] ScopesSupported { get; set; } = ["mcp:tools", "mcp:prompts", "mcp:resources"];
}

/// <summary>
/// Tools configuration.
/// </summary>
public class ToolsConfig
{
    /// <summary>
    /// Allowed base paths for file system operations.
    /// </summary>
    public string[] AllowedBasePaths { get; set; } = [];

    /// <summary>
    /// Maximum file size in bytes for read operations (default 10MB).
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;

    /// <summary>
    /// Maximum number of search results to return.
    /// </summary>
    public int MaxSearchResults { get; set; } = 100;
}
