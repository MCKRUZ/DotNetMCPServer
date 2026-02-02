using MCPServer.Client.Services;
using MCPServer.Contracts.Config;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MCPServer.Client;

/// <summary>
/// Example MCP client application demonstrating how to connect to MCP servers.
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("=== .NET MCP Client Example ===\n");

        // Get the directory where the executable is located
        var exeDirectory = AppContext.BaseDirectory;
        var projectDirectory = Path.GetFullPath(Path.Combine(exeDirectory, "..", "..", ".."));

        // Try to find appsettings.json - check both exe directory and project directory
        var configPath = File.Exists(Path.Combine(exeDirectory, "appsettings.json"))
            ? exeDirectory
            : projectDirectory;

        Console.WriteLine($"Config path: {configPath}\n");

        // Build configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(configPath)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddEnvironmentVariables()
            .AddUserSecrets<McpToolProvider>(optional: true)
            .Build();

        // Display configured servers before connecting
        Console.WriteLine("--- Configured MCP Servers ---\n");
        var serversSection = configuration.GetSection("MCPClient:Servers").GetChildren().ToList();

        if (!serversSection.Any())
        {
            Console.WriteLine("  (No servers configured in appsettings.json)");
        }
        else
        {
            foreach (var server in serversSection)
            {
                var enabled = server.GetValue<bool>("Enabled");
                var type = server.GetValue<string>("Type") ?? "Unknown";
                var url = server.GetValue<string>("Url");
                var command = server.GetValue<string>("Command");
                var description = server.GetValue<string>("Description") ?? "";

                var statusIcon = enabled ? "[ENABLED]" : "[disabled]";
                Console.WriteLine($"  {statusIcon} {server.Key}");
                Console.WriteLine($"      Type:        {type}");
                if (!string.IsNullOrEmpty(url))
                    Console.WriteLine($"      URL:         {url}");
                if (!string.IsNullOrEmpty(command))
                    Console.WriteLine($"      Command:     {command}");
                if (!string.IsNullOrEmpty(description))
                    Console.WriteLine($"      Description: {description}");
                Console.WriteLine();
            }
        }

        Console.WriteLine("\nPress ENTER to connect to MCP servers...");
        Console.ReadLine();

        // Build services
        var services = new ServiceCollection();

        // Add logging
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Add configuration
        services.Configure<MCPClientConfig>(configuration.GetSection(MCPClientConfig.SectionName));

        // Add MCP tool provider
        services.AddSingleton<McpToolProvider>();
        services.AddHttpClient();

        var serviceProvider = services.BuildServiceProvider();

        // Get the MCP tool provider
        var toolProvider = serviceProvider.GetRequiredService<McpToolProvider>();

        try
        {
            Console.WriteLine("\nConnecting to configured MCP servers...\n");

            // Example 1: List all available tools
            Console.WriteLine("--- Available Tools ---");
            var allTools = await toolProvider.GetAllToolsAsync();

            if (allTools.Count == 0)
            {
                Console.WriteLine("No MCP servers configured or available.");
                Console.WriteLine("\nTo configure MCP servers, add them to appsettings.json:");
                Console.WriteLine(@"
{
  ""MCPClient"": {
    ""Servers"": {
      ""file_system"": {
        ""Enabled"": true,
        ""Type"": ""Stdio"",
        ""Command"": ""npx"",
        ""Args"": [""-y"", ""@modelcontextprotocol/server-filesystem"", ""C:/temp""],
        ""StartupTimeoutSeconds"": 30
      }
    }
  }
}");
            }
            else
            {
                foreach (var (serverName, tools) in allTools)
                {
                    Console.WriteLine($"\n[{serverName}] - {tools.Count} tools available:");
                    foreach (var tool in tools)
                    {
                        Console.WriteLine($"  - {tool.Name}: {tool.Description}");
                    }
                }
            }

            // Example 2: Check server availability
            Console.WriteLine("\n--- Server Availability ---");
            var servers = configuration.GetSection("MCPClient:Servers").GetChildren();
            foreach (var server in servers)
            {
                var serverName = server.Key;
                var isAvailable = await toolProvider.IsServerAvailableAsync(serverName);
                Console.WriteLine($"  {serverName}: {(isAvailable ? "Available" : "Not Available")}");
            }

            // Example 3: Test the dotnet_mcp_server tools
            if (await toolProvider.IsServerAvailableAsync("dotnet_mcp_server"))
            {
                const string serverName = "dotnet_mcp_server";

                Console.WriteLine("\n" + new string('=', 50));
                Console.WriteLine("       TESTING MCP SERVER TOOLS");
                Console.WriteLine(new string('=', 50));

                // Test 1: Calculator - Add
                Console.WriteLine("\n[TEST 1] Calculator - Add (5 + 3)");
                try
                {
                    var addResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "add",
                        new Dictionary<string, object?> { ["a"] = 5, ["b"] = 3 });
                    Console.WriteLine($"  Result: {addResult}");
                    Console.WriteLine($"  Status: {(addResult.Contains("8") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 2: Calculator - Multiply
                Console.WriteLine("\n[TEST 2] Calculator - Multiply (7 * 6)");
                try
                {
                    var multiplyResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "multiply",
                        new Dictionary<string, object?> { ["a"] = 7, ["b"] = 6 });
                    Console.WriteLine($"  Result: {multiplyResult}");
                    Console.WriteLine($"  Status: {(multiplyResult.Contains("42") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 3: Calculator - Divide
                Console.WriteLine("\n[TEST 3] Calculator - Divide (100 / 4)");
                try
                {
                    var divideResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "divide",
                        new Dictionary<string, object?> { ["a"] = 100, ["b"] = 4 });
                    Console.WriteLine($"  Result: {divideResult}");
                    Console.WriteLine($"  Status: {(divideResult.Contains("25") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 4: DateTime - Get Current Time
                Console.WriteLine("\n[TEST 4] DateTime - Get Current Time (UTC)");
                try
                {
                    var timeResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "get_current_time",
                        new Dictionary<string, object?>());
                    Console.WriteLine($"  Result: {timeResult}");
                    Console.WriteLine($"  Status: {(timeResult.Contains("Z") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 5: DateTime - Format Date
                Console.WriteLine("\n[TEST 5] DateTime - Format Date (2024-06-15 -> MM/dd/yyyy)");
                try
                {
                    var formatResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "format_date",
                        new Dictionary<string, object?> { ["dateString"] = "2024-06-15", ["outputFormat"] = "MM/dd/yyyy" });
                    Console.WriteLine($"  Result: {formatResult}");
                    Console.WriteLine($"  Status: {(formatResult.Contains("06/15/2024") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 6: DateTime - Add Days
                Console.WriteLine("\n[TEST 6] DateTime - Add Days (2024-01-01 + 30 days)");
                try
                {
                    var addDaysResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "add_days",
                        new Dictionary<string, object?> { ["dateString"] = "2024-01-01", ["days"] = 30 });
                    Console.WriteLine($"  Result: {addDaysResult}");
                    Console.WriteLine($"  Status: {(addDaysResult.Contains("2024-01-31") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 7: DateTime - Date Difference
                Console.WriteLine("\n[TEST 7] DateTime - Date Difference (2024-01-01 to 2024-12-31)");
                try
                {
                    var diffResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "date_difference",
                        new Dictionary<string, object?> { ["startDate"] = "2024-01-01", ["endDate"] = "2024-12-31" });
                    Console.WriteLine($"  Result: {diffResult}");
                    Console.WriteLine($"  Status: {(diffResult.Contains("365") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 8: FileSystem - List Directory
                Console.WriteLine("\n[TEST 8] FileSystem - List Directory (C:/temp/mcp-workspace)");
                try
                {
                    var listResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "list_directory",
                        new Dictionary<string, object?> { ["path"] = "C:/temp/mcp-workspace" });
                    Console.WriteLine($"  Result: {listResult}");
                    Console.WriteLine($"  Status: ✓ PASS (executed successfully)");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 9: FileSystem - Write File
                Console.WriteLine("\n[TEST 9] FileSystem - Write File (test.txt)");
                try
                {
                    var writeResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "write_file",
                        new Dictionary<string, object?>
                        {
                            ["path"] = "C:/temp/mcp-workspace/test.txt",
                            ["content"] = "Hello from MCP Client! Test timestamp: " + DateTime.UtcNow.ToString("o")
                        });
                    Console.WriteLine($"  Result: {writeResult}");
                    Console.WriteLine($"  Status: ✓ PASS");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 10: FileSystem - Read File
                Console.WriteLine("\n[TEST 10] FileSystem - Read File (test.txt)");
                try
                {
                    var readResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "read_file",
                        new Dictionary<string, object?> { ["path"] = "C:/temp/mcp-workspace/test.txt" });
                    Console.WriteLine($"  Result: {readResult}");
                    Console.WriteLine($"  Status: {(readResult.Contains("Hello from MCP Client") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                // Test 11: FileSystem - Path Exists
                Console.WriteLine("\n[TEST 11] FileSystem - Path Exists (test.txt)");
                try
                {
                    var existsResult = await toolProvider.InvokeToolAsync(
                        serverName,
                        "path_exists",
                        new Dictionary<string, object?> { ["path"] = "C:/temp/mcp-workspace/test.txt" });
                    Console.WriteLine($"  Result: {existsResult}");
                    Console.WriteLine($"  Status: {(existsResult.ToLower().Contains("true") || existsResult.Contains("exists") ? "✓ PASS" : "✗ FAIL")}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  Status: ✗ FAIL - {ex.Message}");
                }

                Console.WriteLine("\n" + new string('=', 50));
                Console.WriteLine("       TEST SUITE COMPLETE");
                Console.WriteLine(new string('=', 50));
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
        }
        finally
        {
            // Cleanup
            toolProvider.Dispose();
        }

        Console.WriteLine("\n=== MCP Client Example Complete ===");
        Console.ReadLine();
    }
}
