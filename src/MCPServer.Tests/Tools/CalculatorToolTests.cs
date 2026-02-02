using MCPServer.Tools;
using Xunit;

namespace MCPServer.Tests.Tools;

public class CalculatorToolTests
{
    [Theory]
    [InlineData(2, 3, 5)]
    [InlineData(-1, 1, 0)]
    [InlineData(0, 0, 0)]
    [InlineData(100.5, 200.5, 301)]
    public void Add_ReturnsCorrectSum(double a, double b, double expected)
    {
        // Act
        var result = CalculatorTool.Add(a, b);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(5, 3, 2)]
    [InlineData(3, 5, -2)]
    [InlineData(0, 0, 0)]
    [InlineData(100.5, 50.5, 50)]
    public void Subtract_ReturnsCorrectDifference(double a, double b, double expected)
    {
        // Act
        var result = CalculatorTool.Subtract(a, b);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(2, 3, 6)]
    [InlineData(-2, 3, -6)]
    [InlineData(0, 100, 0)]
    [InlineData(2.5, 4, 10)]
    public void Multiply_ReturnsCorrectProduct(double a, double b, double expected)
    {
        // Act
        var result = CalculatorTool.Multiply(a, b);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(6, 3, 2)]
    [InlineData(-6, 3, -2)]
    [InlineData(10, 4, 2.5)]
    [InlineData(0, 5, 0)]
    public void Divide_ReturnsCorrectQuotient(double a, double b, double expected)
    {
        // Act
        var result = CalculatorTool.Divide(a, b);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Divide_ByZero_ThrowsDivideByZeroException()
    {
        // Act & Assert
        var exception = Assert.Throws<DivideByZeroException>(() => CalculatorTool.Divide(10, 0));
        Assert.Equal("Cannot divide by zero.", exception.Message);
    }
}
