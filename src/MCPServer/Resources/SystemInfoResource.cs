using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace MCPServer.Resources;

/// <summary>
/// Provides system information as MCP resources.
/// </summary>
[McpServerResourceType]
public static class SystemInfoResource
{
    /// <summary>
    /// Returns information about the server runtime environment.
    /// </summary>
    [McpServerResource(UriTemplate = "system://info/runtime", Name = "Runtime Information")]
    public static ResourceContents GetRuntimeInfo()
    {
        var info = new
        {
            DotNetVersion = RuntimeInformation.FrameworkDescription,
            OsDescription = RuntimeInformation.OSDescription,
            OsArchitecture = RuntimeInformation.OSArchitecture.ToString(),
            ProcessArchitecture = RuntimeInformation.ProcessArchitecture.ToString(),
            RuntimeIdentifier = RuntimeInformation.RuntimeIdentifier,
            MachineName = Environment.MachineName,
            ProcessorCount = Environment.ProcessorCount,
            Is64BitOperatingSystem = Environment.Is64BitOperatingSystem,
            Is64BitProcess = Environment.Is64BitProcess,
            SystemDirectory = Environment.SystemDirectory,
            CurrentDirectory = Environment.CurrentDirectory,
            UserName = Environment.UserName,
            ServerTimestamp = DateTime.UtcNow.ToString("o")
        };

        return new TextResourceContents
        {
            Uri = "system://info/runtime",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true })
        };
    }

    /// <summary>
    /// Returns current server memory usage information.
    /// </summary>
    [McpServerResource(UriTemplate = "system://info/memory", Name = "Memory Usage")]
    public static ResourceContents GetMemoryInfo()
    {
        var process = System.Diagnostics.Process.GetCurrentProcess();

        var info = new
        {
            WorkingSet64Mb = process.WorkingSet64 / (1024 * 1024),
            PrivateMemoryMb = process.PrivateMemorySize64 / (1024 * 1024),
            VirtualMemoryMb = process.VirtualMemorySize64 / (1024 * 1024),
            GcTotalMemoryMb = GC.GetTotalMemory(false) / (1024 * 1024),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            Timestamp = DateTime.UtcNow.ToString("o")
        };

        return new TextResourceContents
        {
            Uri = "system://info/memory",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true })
        };
    }

    /// <summary>
    /// Returns available environment variables (non-sensitive).
    /// </summary>
    [McpServerResource(UriTemplate = "system://info/environment", Name = "Environment Variables")]
    public static ResourceContents GetEnvironmentInfo()
    {
        // Only return non-sensitive environment variables
        var sensitivePatterns = new[] { "KEY", "SECRET", "PASSWORD", "TOKEN", "CREDENTIAL", "AUTH" };

        var safeVars = Environment.GetEnvironmentVariables()
            .Cast<System.Collections.DictionaryEntry>()
            .Where(e => !sensitivePatterns.Any(p =>
                e.Key.ToString()!.Contains(p, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(e => e.Key.ToString())
            .ToDictionary(
                e => e.Key.ToString()!,
                e => e.Value?.ToString() ?? "");

        var info = new
        {
            Variables = safeVars,
            TotalCount = Environment.GetEnvironmentVariables().Count,
            FilteredCount = safeVars.Count,
            Note = "Sensitive variables (containing KEY, SECRET, PASSWORD, TOKEN, CREDENTIAL, AUTH) are hidden",
            Timestamp = DateTime.UtcNow.ToString("o")
        };

        return new TextResourceContents
        {
            Uri = "system://info/environment",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true })
        };
    }
}
