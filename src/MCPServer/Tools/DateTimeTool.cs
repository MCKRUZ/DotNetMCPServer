using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Globalization;

namespace MCPServer.Tools;

/// <summary>
/// A date and time utility tool demonstrating MCP tool implementation.
/// </summary>
[McpServerToolType]
public static class DateTimeTool
{
    /// <summary>
    /// Gets the current date and time in UTC.
    /// </summary>
    [McpServerTool]
    [Description("Gets the current date and time in UTC in ISO 8601 format.")]
    public static string GetCurrentTime()
    {
        return DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Gets the current date and time in a specific timezone.
    /// </summary>
    [McpServerTool]
    [Description("Gets the current date and time in a specific timezone.")]
    public static string GetTimeInTimezone(
        [Description("The timezone ID (e.g., 'America/New_York', 'Europe/London', 'Asia/Tokyo')")] string timezone)
    {
        try
        {
            var tz = TimeZoneInfo.FindSystemTimeZoneById(timezone);
            var localTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            return $"{localTime:yyyy-MM-dd HH:mm:ss} ({tz.DisplayName})";
        }
        catch (TimeZoneNotFoundException)
        {
            throw new ArgumentException($"Unknown timezone: {timezone}");
        }
    }

    /// <summary>
    /// Formats a date string from one format to another.
    /// </summary>
    [McpServerTool]
    [Description("Parses a date string and reformats it to a specified format.")]
    public static string FormatDate(
        [Description("The date string to format (e.g., '2024-01-15', 'January 15, 2024')")] string dateString,
        [Description("The desired output format (e.g., 'yyyy-MM-dd', 'MMMM dd, yyyy', 'dd/MM/yyyy')")] string outputFormat)
    {
        if (!DateTime.TryParse(dateString, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new ArgumentException($"Unable to parse date: {dateString}");
        }

        return date.ToString(outputFormat, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Calculates the difference between two dates.
    /// </summary>
    [McpServerTool]
    [Description("Calculates the difference between two dates.")]
    public static string DateDifference(
        [Description("The start date (e.g., '2024-01-01')")] string startDate,
        [Description("The end date (e.g., '2024-12-31')")] string endDate)
    {
        if (!DateTime.TryParse(startDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
        {
            throw new ArgumentException($"Unable to parse start date: {startDate}");
        }

        if (!DateTime.TryParse(endDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var end))
        {
            throw new ArgumentException($"Unable to parse end date: {endDate}");
        }

        var diff = end - start;
        return $"{Math.Abs(diff.Days)} days, {Math.Abs(diff.Hours)} hours, {Math.Abs(diff.Minutes)} minutes";
    }

    /// <summary>
    /// Adds a specified number of days to a date.
    /// </summary>
    [McpServerTool]
    [Description("Adds a specified number of days to a date.")]
    public static string AddDays(
        [Description("The starting date (e.g., '2024-01-15')")] string dateString,
        [Description("The number of days to add (can be negative to subtract)")] int days)
    {
        if (!DateTime.TryParse(dateString, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            throw new ArgumentException($"Unable to parse date: {dateString}");
        }

        return date.AddDays(days).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
