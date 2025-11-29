using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent;

/// <summary>
/// Configuration options for AgenTerraAgent.
/// </summary>
public class AgenTerraAgentOptions
{
    /// <summary>
    /// Gets or sets the agent name.
    /// </summary>
    public string Name { get; set; } = "AgenTerra Assistant";

    /// <summary>
    /// Gets or sets the system instructions for the agent.
    /// </summary>
    public string? SystemInstructions { get; set; }

    /// <summary>
    /// Gets or sets whether to enable reasoning tools (think/analyze).
    /// </summary>
    public bool EnableReasoningTools { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to enable knowledge/document tools.
    /// </summary>
    public bool EnableKnowledgeTools { get; set; } = true;

    /// <summary>
    /// Gets or sets the session ID for state management.
    /// If null, a new session ID will be generated.
    /// </summary>
    public string? SessionId { get; set; }

    /// <summary>
    /// Gets or sets the tools available to the agent.
    /// This is set internally by the builder.
    /// </summary>
    internal IReadOnlyList<AIFunction> Tools { get; set; } = Array.Empty<AIFunction>();

    /// <summary>
    /// Gets the default system instructions that guide the agent to use reasoning tools effectively.
    /// </summary>
    public const string DefaultSystemInstructions = """
        You are an AI assistant with advanced reasoning capabilities.

        When solving complex problems or answering questions that require analysis:

        1. **Think First**: Use the 'think' tool to break down the problem:
           - Identify key components
           - Consider different approaches
           - Plan your steps

        2. **Analyze Progress**: Use the 'analyze' tool after each step:
           - Evaluate what you learned
           - Decide if you need more information
           - Determine the next action (continue, validate, or final_answer)

        3. **Use Knowledge Tools**: When you need information from documents:
           - Use 'read_document' to extract text from files
           - Reference the content in your reasoning

        Always show your work through these tools - it helps ensure accuracy and transparency.
        """;
}
