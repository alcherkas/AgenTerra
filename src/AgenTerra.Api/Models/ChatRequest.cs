namespace AgenTerra.Api.Models;

/// <summary>
/// Request model for chat endpoint.
/// </summary>
public record ChatRequest
{
    /// <summary>
    /// The user message to send to the agent.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Optional session ID for conversation continuity.
    /// If not provided, a new session will be created.
    /// </summary>
    public string? SessionId { get; init; }

    /// <summary>
    /// Optional system prompt to override default agent instructions.
    /// </summary>
    public string? SystemPrompt { get; init; }
}
