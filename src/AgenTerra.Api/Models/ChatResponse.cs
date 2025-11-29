namespace AgenTerra.Api.Models;

/// <summary>
/// Response model for chat endpoint.
/// </summary>
public record AgentChatResponse
{
    /// <summary>
    /// The agent's response message.
    /// </summary>
    public required string Response { get; init; }

    /// <summary>
    /// The session ID for this conversation.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// Reasoning steps recorded during this response (if any).
    /// </summary>
    public IReadOnlyList<ReasoningStepResponse>? ReasoningSteps { get; init; }

    /// <summary>
    /// List of tools invoked during this response.
    /// </summary>
    public IReadOnlyList<string>? ToolsUsed { get; init; }
}

/// <summary>
/// A reasoning step in the agent's thinking process.
/// </summary>
public record ReasoningStepResponse
{
    /// <summary>
    /// The type of reasoning step (Think or Analyze).
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// A brief title describing this step.
    /// </summary>
    public required string Title { get; init; }

    /// <summary>
    /// The content of the reasoning step.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Confidence level (0.0 to 1.0).
    /// </summary>
    public required double Confidence { get; init; }

    /// <summary>
    /// When this step was recorded.
    /// </summary>
    public required DateTime Timestamp { get; init; }
}
