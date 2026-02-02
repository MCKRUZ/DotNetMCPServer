using ModelContextProtocol.Server;
using System.ComponentModel;

namespace MCPServer.Tools;

/// <summary>
/// A simple calculator tool demonstrating MCP tool implementation.
/// </summary>
[McpServerToolType]
public static class CalculatorTool
{
    /// <summary>
    /// Adds two numbers together.
    /// </summary>
    [McpServerTool]
    [Description("Adds two numbers together and returns the sum.")]
    public static double Add(
        [Description("The first number to add")] double a,
        [Description("The second number to add")] double b)
    {
        return a + b;
    }

    /// <summary>
    /// Subtracts the second number from the first.
    /// </summary>
    [McpServerTool]
    [Description("Subtracts the second number from the first and returns the difference.")]
    public static double Subtract(
        [Description("The number to subtract from")] double a,
        [Description("The number to subtract")] double b)
    {
        return a - b;
    }

    /// <summary>
    /// Multiplies two numbers together.
    /// </summary>
    [McpServerTool]
    [Description("Multiplies two numbers together and returns the product.")]
    public static double Multiply(
        [Description("The first number to multiply")] double a,
        [Description("The second number to multiply")] double b)
    {
        return a * b;
    }

    /// <summary>
    /// Divides the first number by the second.
    /// </summary>
    [McpServerTool]
    [Description("Divides the first number by the second and returns the quotient.")]
    public static double Divide(
        [Description("The dividend (number to be divided)")] double a,
        [Description("The divisor (number to divide by)")] double b)
    {
        if (b == 0)
        {
            throw new DivideByZeroException("Cannot divide by zero.");
        }
        return a / b;
    }
}
