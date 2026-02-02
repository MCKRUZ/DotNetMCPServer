using MCPServer.Contracts.Config;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.Text.Json;

namespace MCPServer.Resources;

/// <summary>
/// Provides configuration information as MCP resources.
/// </summary>
[McpServerResourceType]
public class ConfigurationResource
{
    private readonly MCPServerConfig _config;

    public ConfigurationResource(IOptions<MCPServerConfig> config)
    {
        _config = config.Value;
    }

    /// <summary>
    /// Returns current server configuration (non-sensitive).
    /// </summary>
    [McpServerResource(UriTemplate = "config://server", Name = "Server Configuration")]
    public ResourceContents GetServerConfig()
    {
        // Return config with sensitive values masked
        var safeConfig = new
        {
            ServerInfo = _config.ServerInfo,
            RateLimit = _config.RateLimit,
            Security = new
            {
                _config.Security.RequireAuthentication,
                _config.Security.EnableHttpsRedirection,
                _config.Security.EnableHsts,
                _config.Security.ScopesSupported,
                AllowedOriginsConfigured = !string.IsNullOrEmpty(_config.Security.AllowedOrigins)
            },
            Tools = new
            {
                AllowedBasePathsCount = _config.Tools.AllowedBasePaths.Length,
                AllowedBasePaths = _config.Tools.AllowedBasePaths,
                _config.Tools.MaxFileSizeBytes,
                _config.Tools.MaxSearchResults
            },
            Authentication = new
            {
                IsConfigured = _config.AzureEntra.IsConfigured,
                TenantIdConfigured = !string.IsNullOrEmpty(_config.AzureEntra.TenantId),
                ClientIdConfigured = !string.IsNullOrEmpty(_config.AzureEntra.ClientId)
            },
            Timestamp = DateTime.UtcNow.ToString("o")
        };

        return new TextResourceContents
        {
            Uri = "config://server",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(safeConfig, new JsonSerializerOptions { WriteIndented = true })
        };
    }

    /// <summary>
    /// Returns available tools configuration.
    /// </summary>
    [McpServerResource(UriTemplate = "config://tools", Name = "Tools Configuration")]
    public ResourceContents GetToolsConfig()
    {
        var toolsInfo = new
        {
            AllowedBasePaths = _config.Tools.AllowedBasePaths,
            MaxFileSizeBytes = _config.Tools.MaxFileSizeBytes,
            MaxFileSizeMB = _config.Tools.MaxFileSizeBytes / (1024 * 1024),
            MaxSearchResults = _config.Tools.MaxSearchResults,
            AvailableTools = new[]
            {
                new { Name = "Calculator", Description = "Basic arithmetic operations (add, subtract, multiply, divide)" },
                new { Name = "DateTime", Description = "Date and time utilities (current time, formatting, calculations)" },
                new { Name = "FileSystem", Description = "Secure file operations (read, write, list, search)" }
            },
            Timestamp = DateTime.UtcNow.ToString("o")
        };

        return new TextResourceContents
        {
            Uri = "config://tools",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(toolsInfo, new JsonSerializerOptions { WriteIndented = true })
        };
    }
}
