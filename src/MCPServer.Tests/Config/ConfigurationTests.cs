using MCPServer.Contracts.Config;
using Xunit;

namespace MCPServer.Tests.Config;

public class ConfigurationTests
{
    [Fact]
    public void MCPServerConfig_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var config = new MCPServerConfig();

        // Assert
        Assert.Equal("DotNet-MCPServer", config.ServerInfo.Name);
        Assert.Equal("1.0.0", config.ServerInfo.Version);
        Assert.Equal(60, config.ServerInfo.InitializationTimeoutSeconds);
        Assert.True(config.RateLimit.Enabled);
        Assert.Equal(100, config.RateLimit.PermitLimit);
        Assert.Equal(60, config.RateLimit.WindowSeconds);
        Assert.True(config.Security.RequireAuthentication);
        Assert.True(config.Security.EnableHttpsRedirection);
        Assert.True(config.Security.EnableHsts);
    }

    [Fact]
    public void EntraConfig_IsConfigured_ReturnsFalseWhenEmpty()
    {
        // Arrange
        var config = new EntraConfig();

        // Assert
        Assert.False(config.IsConfigured);
    }

    [Fact]
    public void EntraConfig_IsConfigured_ReturnsTrueWhenConfigured()
    {
        // Arrange
        var config = new EntraConfig
        {
            TenantId = "test-tenant-id",
            ClientId = "test-client-id"
        };

        // Assert
        Assert.True(config.IsConfigured);
    }

    [Fact]
    public void MCPServerDefinition_DefaultValues_AreCorrect()
    {
        // Arrange & Act
        var definition = new MCPServerDefinition();

        // Assert
        Assert.True(definition.Enabled);
        Assert.Equal(MCPServerType.Stdio, definition.Type);
        Assert.Equal(string.Empty, definition.Command);
        Assert.Empty(definition.Args);
        Assert.Empty(definition.Env);
        Assert.Equal(30, definition.StartupTimeoutSeconds);
        Assert.False(definition.RequiresAuth);
        Assert.False(definition.IsRemoteServer);
    }

    [Theory]
    [InlineData(MCPServerType.Http, true)]
    [InlineData(MCPServerType.Sse, true)]
    [InlineData(MCPServerType.Stdio, false)]
    public void MCPServerDefinition_IsRemoteServer_ReturnsCorrectValue(
        MCPServerType type,
        bool expectedIsRemote)
    {
        // Arrange
        var definition = new MCPServerDefinition { Type = type };

        // Assert
        Assert.Equal(expectedIsRemote, definition.IsRemoteServer);
    }

    [Fact]
    public void MCPServerAuthConfig_IsConfigured_ReturnsTrueForBearer()
    {
        // Arrange
        var config = new MCPServerAuthConfig
        {
            Type = MCPServerAuthType.Bearer,
            Token = "test-token"
        };

        // Assert
        Assert.True(config.IsConfigured);
    }

    [Fact]
    public void MCPServerAuthConfig_IsConfigured_ReturnsTrueForApiKey()
    {
        // Arrange
        var config = new MCPServerAuthConfig
        {
            Type = MCPServerAuthType.ApiKey,
            ApiKey = "test-api-key"
        };

        // Assert
        Assert.True(config.IsConfigured);
    }

    [Fact]
    public void MCPServerAuthConfig_IsConfigured_ReturnsFalseForNone()
    {
        // Arrange
        var config = new MCPServerAuthConfig { Type = MCPServerAuthType.None };

        // Assert
        Assert.False(config.IsConfigured);
    }
}
