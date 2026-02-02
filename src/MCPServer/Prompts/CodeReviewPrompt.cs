using ModelContextProtocol.Server;
using System.ComponentModel;

namespace MCPServer.Prompts;

/// <summary>
/// Prompts for code review assistance.
/// </summary>
[McpServerPromptType]
public static class CodeReviewPrompt
{
    /// <summary>
    /// A prompt for reviewing code for best practices and potential issues.
    /// </summary>
    [McpServerPrompt]
    [Description("Generates a prompt for reviewing code for best practices, potential issues, and improvements.")]
    public static string ReviewCode(
        [Description("The code to review")] string code,
        [Description("The programming language (e.g., 'csharp', 'typescript', 'python')")] string language,
        [Description("Optional focus area: 'security', 'performance', 'readability', 'all'")] string? focusArea = "all")
    {
        var focusInstructions = focusArea?.ToLowerInvariant() switch
        {
            "security" => "Focus primarily on security vulnerabilities, injection risks, and authentication/authorization issues.",
            "performance" => "Focus primarily on performance issues, memory usage, and optimization opportunities.",
            "readability" => "Focus primarily on code readability, naming conventions, and documentation.",
            _ => "Review all aspects: security, performance, readability, and best practices."
        };

        return $"""
            Please review the following {language} code:

            ```{language}
            {code}
            ```

            {focusInstructions}

            Provide your feedback in the following format:
            1. **Summary**: Brief overview of the code quality
            2. **Issues Found**: List of issues categorized by severity (Critical, High, Medium, Low)
            3. **Suggestions**: Specific improvements with code examples
            4. **Best Practices**: Any violated best practices
            5. **Overall Rating**: Rate the code quality on a scale of 1-10
            """;
    }

    /// <summary>
    /// A prompt for generating unit tests for code.
    /// </summary>
    [McpServerPrompt]
    [Description("Generates a prompt for creating unit tests for provided code.")]
    public static string GenerateTests(
        [Description("The code to generate tests for")] string code,
        [Description("The programming language (e.g., 'csharp', 'typescript', 'python')")] string language,
        [Description("The testing framework (e.g., 'xunit', 'jest', 'pytest')")] string framework)
    {
        return $"""
            Please generate comprehensive unit tests for the following {language} code using {framework}:

            ```{language}
            {code}
            ```

            Requirements:
            1. Cover all public methods and properties
            2. Include edge cases and error scenarios
            3. Use descriptive test names following the pattern: MethodName_Scenario_ExpectedResult
            4. Mock external dependencies where appropriate
            5. Aim for at least 80% code coverage
            6. Include both positive and negative test cases
            7. Add comments explaining complex test scenarios

            Generate the tests in a format that can be directly copied into a test file.
            """;
    }

    /// <summary>
    /// A prompt for refactoring code.
    /// </summary>
    [McpServerPrompt]
    [Description("Generates a prompt for refactoring code based on a specified goal.")]
    public static string RefactorCode(
        [Description("The code to refactor")] string code,
        [Description("The programming language (e.g., 'csharp', 'typescript', 'python')")] string language,
        [Description("The refactoring goal (e.g., 'simplify', 'extract-method', 'apply-patterns', 'improve-naming')")] string goal)
    {
        return $"""
            Please refactor the following {language} code with the goal: {goal}

            Original code:
            ```{language}
            {code}
            ```

            Please provide:
            1. **Refactored Code**: The improved version
            2. **Changes Made**: List of specific changes
            3. **Rationale**: Why each change improves the code
            4. **Before/After Comparison**: Key differences highlighted

            Ensure the refactored code:
            - Maintains the same functionality
            - Follows {language} best practices
            - Is more readable and maintainable
            - Has appropriate error handling
            """;
    }
}
