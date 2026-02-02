using MCPServer.Tools;
using Xunit;

namespace MCPServer.Tests.Tools;

public class DateTimeToolTests
{
    [Fact]
    public void GetCurrentTime_ReturnsValidIso8601Format()
    {
        // Act
        var result = DateTimeTool.GetCurrentTime();

        // Assert
        Assert.NotNull(result);
        Assert.True(DateTime.TryParse(result, out _));
        // ISO 8601 format ends with 'Z' for UTC
        Assert.EndsWith("Z", result);
    }

    [Theory]
    [InlineData("2024-01-15", "yyyy-MM-dd", "2024-01-15")]
    [InlineData("2024-01-15", "MM/dd/yyyy", "01/15/2024")]
    [InlineData("2024-01-15", "MMMM dd, yyyy", "January 15, 2024")]
    public void FormatDate_ReturnsCorrectFormat(string input, string format, string expected)
    {
        // Act
        var result = DateTimeTool.FormatDate(input, format);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void FormatDate_InvalidDate_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => DateTimeTool.FormatDate("not-a-date", "yyyy-MM-dd"));
        Assert.Contains("Unable to parse date", exception.Message);
    }

    [Theory]
    [InlineData("2024-01-01", "2024-01-15", "14 days")]
    [InlineData("2024-01-01", "2024-01-01", "0 days")]
    public void DateDifference_ReturnsCorrectDifference(string start, string end, string expectedDays)
    {
        // Act
        var result = DateTimeTool.DateDifference(start, end);

        // Assert
        Assert.Contains(expectedDays, result);
    }

    [Theory]
    [InlineData("2024-01-15", 10, "2024-01-25")]
    [InlineData("2024-01-15", -10, "2024-01-05")]
    [InlineData("2024-01-31", 1, "2024-02-01")]
    public void AddDays_ReturnsCorrectDate(string input, int days, string expected)
    {
        // Act
        var result = DateTimeTool.AddDays(input, days);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void GetTimeInTimezone_InvalidTimezone_ThrowsArgumentException()
    {
        // Act & Assert
        var exception = Assert.Throws<ArgumentException>(
            () => DateTimeTool.GetTimeInTimezone("Invalid/Timezone"));
        Assert.Contains("Unknown timezone", exception.Message);
    }
}
