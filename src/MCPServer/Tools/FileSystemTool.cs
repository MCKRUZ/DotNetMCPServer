using MCPServer.Contracts.Config;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text;

namespace MCPServer.Tools;

/// <summary>
/// A secure file system tool demonstrating MCP tool implementation with path validation.
/// </summary>
[McpServerToolType]
public class FileSystemTool
{
    private readonly MCPServerConfig _config;
    private readonly HashSet<string> _allowedBasePaths;

    public FileSystemTool(IOptions<MCPServerConfig> config)
    {
        _config = config.Value;
        _allowedBasePaths = new HashSet<string>(
            _config.Tools.AllowedBasePaths.Select(Path.GetFullPath),
            StringComparer.OrdinalIgnoreCase);

        // Always allow current directory in development
        _allowedBasePaths.Add(Directory.GetCurrentDirectory());
    }

    /// <summary>
    /// Reads the contents of a file.
    /// </summary>
    [McpServerTool]
    [Description("Reads the contents of a text file and returns them as a string.")]
    public async Task<string> ReadFileAsync(
        [Description("The path to the file to read")] string path,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(path);
        ValidatePath(fullPath, allowWrite: false);

        var fileInfo = new FileInfo(fullPath);
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException($"File not found: {path}");
        }

        if (fileInfo.Length > _config.Tools.MaxFileSizeBytes)
        {
            throw new IOException(
                $"File too large: {fileInfo.Length} bytes (max {_config.Tools.MaxFileSizeBytes})");
        }

        return await File.ReadAllTextAsync(fullPath, cancellationToken);
    }

    /// <summary>
    /// Writes content to a file.
    /// </summary>
    [McpServerTool]
    [Description("Writes content to a text file, creating it if it doesn't exist.")]
    public async Task<string> WriteFileAsync(
        [Description("The path to the file to write")] string path,
        [Description("The content to write to the file")] string content,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(path);
        ValidatePath(fullPath, allowWrite: true);

        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(fullPath, content, cancellationToken);
        return $"Successfully wrote {content.Length} characters to {path}";
    }

    /// <summary>
    /// Lists files and directories in a path.
    /// </summary>
    [McpServerTool]
    [Description("Lists files and directories in the specified path.")]
    public Task<string> ListDirectoryAsync(
        [Description("The directory path to list")] string path,
        [Description("Optional file pattern filter (e.g., '*.txt', '*.cs')")] string? pattern = null)
    {
        var fullPath = ResolvePath(path);
        ValidatePath(fullPath, allowWrite: false);

        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {path}");
        }

        var sb = new StringBuilder();

        // List directories first
        var directories = Directory.GetDirectories(fullPath);
        foreach (var dir in directories)
        {
            sb.AppendLine($"[DIR] {Path.GetFileName(dir)}/");
        }

        // List files matching pattern
        var searchPattern = string.IsNullOrEmpty(pattern) ? "*" : pattern;
        var files = Directory.GetFiles(fullPath, searchPattern);
        foreach (var file in files)
        {
            var info = new FileInfo(file);
            sb.AppendLine($"[FILE] {Path.GetFileName(file)} ({info.Length:N0} bytes)");
        }

        if (sb.Length == 0)
        {
            return Task.FromResult("Directory is empty");
        }

        return Task.FromResult(sb.ToString().TrimEnd());
    }

    /// <summary>
    /// Searches for files containing a specific term.
    /// </summary>
    [McpServerTool]
    [Description("Searches for files containing a specific term in their contents.")]
    public async Task<string> SearchFilesAsync(
        [Description("The directory path to search in")] string path,
        [Description("The term to search for in file contents")] string searchTerm,
        [Description("Optional file pattern filter (e.g., '*.cs', '*.txt')")] string? pattern = null,
        CancellationToken cancellationToken = default)
    {
        var fullPath = ResolvePath(path);
        ValidatePath(fullPath, allowWrite: false);

        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {path}");
        }

        var sb = new StringBuilder();
        var searchPattern = string.IsNullOrEmpty(pattern) ? "*.*" : pattern;
        var count = 0;

        foreach (var file in Directory.EnumerateFiles(fullPath, searchPattern, SearchOption.AllDirectories))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (count >= _config.Tools.MaxSearchResults)
            {
                sb.AppendLine($"\n... (truncated, max {_config.Tools.MaxSearchResults} results)");
                break;
            }

            try
            {
                var content = await File.ReadAllTextAsync(file, cancellationToken);
                var lines = content.Split('\n');

                for (var i = 0; i < lines.Length; i++)
                {
                    if (lines[i].Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                    {
                        var relativePath = Path.GetRelativePath(fullPath, file);
                        var snippet = lines[i].Trim();
                        if (snippet.Length > 100)
                        {
                            snippet = snippet[..100] + "...";
                        }

                        sb.AppendLine($"{relativePath}:{i + 1}: {snippet}");
                        count++;

                        if (count >= _config.Tools.MaxSearchResults)
                        {
                            break;
                        }
                    }
                }
            }
            catch
            {
                // Skip files that can't be read
            }
        }

        if (sb.Length == 0)
        {
            return $"No matches found for '{searchTerm}'";
        }

        return $"Found {count} matches:\n\n{sb.ToString().TrimEnd()}";
    }

    /// <summary>
    /// Checks if a file or directory exists.
    /// </summary>
    [McpServerTool]
    [Description("Checks if a file or directory exists at the specified path.")]
    public Task<string> PathExistsAsync(
        [Description("The path to check")] string path)
    {
        var fullPath = ResolvePath(path);

        if (!IsPathAllowed(fullPath))
        {
            return Task.FromResult("Path is outside allowed directories");
        }

        if (File.Exists(fullPath))
        {
            var info = new FileInfo(fullPath);
            return Task.FromResult($"File exists: {path} ({info.Length:N0} bytes, modified {info.LastWriteTimeUtc:u})");
        }

        if (Directory.Exists(fullPath))
        {
            return Task.FromResult($"Directory exists: {path}");
        }

        return Task.FromResult($"Path does not exist: {path}");
    }

    #region Private Methods

    private string ResolvePath(string path)
    {
        if (string.IsNullOrEmpty(path))
        {
            throw new ArgumentException("Path cannot be empty", nameof(path));
        }

        if (Path.IsPathRooted(path))
        {
            return Path.GetFullPath(path);
        }

        // Try to resolve against each allowed base path
        foreach (var basePath in _allowedBasePaths)
        {
            var combined = Path.GetFullPath(Path.Combine(basePath, path));
            if (IsPathAllowed(combined))
            {
                return combined;
            }
        }

        // Default to current directory
        return Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), path));
    }

    private bool IsPathAllowed(string fullPath)
    {
        var normalizedPath = Path.GetFullPath(fullPath);

        foreach (var basePath in _allowedBasePaths)
        {
            var normalizedBase = Path.GetFullPath(basePath);
            if (normalizedPath.StartsWith(normalizedBase, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private void ValidatePath(string fullPath, bool allowWrite)
    {
        if (!IsPathAllowed(fullPath))
        {
            throw new UnauthorizedAccessException(
                $"Path '{fullPath}' is outside allowed directories.");
        }

        if (allowWrite)
        {
            // Prevent writing to sensitive system directories
            var systemDirs = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                Environment.GetFolderPath(Environment.SpecialFolder.System),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonProgramFilesX86)
            };

            foreach (var sysDir in systemDirs)
            {
                if (!string.IsNullOrEmpty(sysDir) &&
                    fullPath.StartsWith(sysDir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    throw new UnauthorizedAccessException(
                        $"Cannot write to system directory: {fullPath}");
                }
            }
        }
    }

    #endregion
}
