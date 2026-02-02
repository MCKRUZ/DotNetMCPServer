using ModelContextProtocol.Server;
using System.ComponentModel;

namespace MCPServer.Prompts;

/// <summary>
/// Prompts for documentation generation.
/// </summary>
[McpServerPromptType]
public static class DocumentationPrompt
{
    /// <summary>
    /// A prompt for generating API documentation.
    /// </summary>
    [McpServerPrompt]
    [Description("Generates API documentation for code including XML docs, JSDoc, or docstrings.")]
    public static string GenerateApiDocs(
        [Description("The code to document")] string code,
        [Description("The programming language (e.g., 'csharp', 'typescript', 'python')")] string language,
        [Description("Documentation style: 'xmldoc' (C#), 'jsdoc' (JS/TS), 'docstring' (Python)")] string style)
    {
        var styleInstructions = style.ToLowerInvariant() switch
        {
            "xmldoc" => "Use C# XML documentation comments with <summary>, <param>, <returns>, and <exception> tags.",
            "jsdoc" => "Use JSDoc comments with @description, @param, @returns, @throws, and @example tags.",
            "docstring" => "Use Python docstrings with Google or NumPy style including Args, Returns, Raises, and Examples sections.",
            _ => "Use the standard documentation format for the language."
        };

        return $"""
            Please generate comprehensive API documentation for the following {language} code:

            ```{language}
            {code}
            ```

            Documentation style: {style}
            {styleInstructions}

            For each public member, include:
            1. A clear, concise summary
            2. Parameter descriptions with types
            3. Return value description
            4. Exceptions that may be thrown
            5. Usage examples where appropriate

            Return the code with complete documentation comments added.
            """;
    }

    /// <summary>
    /// A prompt for generating a README file.
    /// </summary>
    [McpServerPrompt]
    [Description("Generates a professional README.md file for a project.")]
    public static string GenerateReadme(
        [Description("The name of the project")] string projectName,
        [Description("A brief description of what the project does")] string description,
        [Description("Comma-separated list of key features")] string features)
    {
        return $"""
            Please generate a professional README.md file for the following project:

            **Project Name**: {projectName}
            **Description**: {description}
            **Key Features**: {features}

            Include these sections:
            1. Project title and badges (build status, version, license)
            2. Description and motivation
            3. Features list with brief explanations
            4. Prerequisites and requirements
            5. Installation instructions
            6. Quick start / Getting started guide
            7. Usage examples with code
            8. Configuration options
            9. API reference (if applicable)
            10. Contributing guidelines
            11. License information
            12. Contact/support information

            Use proper Markdown formatting with:
            - Clear headings hierarchy
            - Code blocks with language specification
            - Tables where appropriate
            - Links to relevant resources
            """;
    }

    /// <summary>
    /// A prompt for explaining code.
    /// </summary>
    [McpServerPrompt]
    [Description("Generates a detailed explanation of code for a specific audience level.")]
    public static string ExplainCode(
        [Description("The code to explain")] string code,
        [Description("The programming language (e.g., 'csharp', 'typescript', 'python')")] string language,
        [Description("Target audience: 'beginner', 'intermediate', 'expert'")] string audience)
    {
        var audienceInstructions = audience.ToLowerInvariant() switch
        {
            "beginner" => "Explain concepts from first principles, avoid jargon, use analogies, and include links to learning resources.",
            "intermediate" => "Assume familiarity with programming basics, focus on patterns and best practices.",
            "expert" => "Focus on advanced concepts, performance implications, and architectural decisions.",
            _ => "Provide a balanced explanation suitable for developers with mixed experience levels."
        };

        return $"""
            Please explain the following {language} code for a {audience} audience:

            ```{language}
            {code}
            ```

            {audienceInstructions}

            Structure your explanation as follows:
            1. **Overview**: What does this code do at a high level?
            2. **Line-by-Line Breakdown**: Explain each significant section
            3. **Key Concepts**: What programming concepts are being used?
            4. **Data Flow**: How does data move through the code?
            5. **Edge Cases**: What edge cases does this handle (or not handle)?
            6. **Potential Improvements**: What could be improved?
            """;
    }
}
