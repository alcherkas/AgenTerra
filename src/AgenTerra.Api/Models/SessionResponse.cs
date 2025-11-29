namespace AgenTerra.Api.Models;

/// <summary>
/// Response model for session state retrieval.
/// </summary>
public record SessionResponse
{
    /// <summary>
    /// The session ID.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// Key-value state storage for the session.
    /// </summary>
    public required Dictionary<string, object?> State { get; init; }

    /// <summary>
    /// When the session was created.
    /// </summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// When the session was last updated.
    /// </summary>
    public required DateTime UpdatedAt { get; init; }
}

/// <summary>
/// Response model for listing all sessions.
/// </summary>
public record SessionListResponse
{
    /// <summary>
    /// The list of sessions.
    /// </summary>
    public required IReadOnlyList<SessionSummary> Sessions { get; init; }
}

/// <summary>
/// Summary information for a session.
/// </summary>
public record SessionSummary
{
    /// <summary>
    /// The session ID.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// When the session was created.
    /// </summary>
    public required DateTime CreatedAt { get; init; }

    /// <summary>
    /// When the session was last updated.
    /// </summary>
    public required DateTime UpdatedAt { get; init; }

    /// <summary>
    /// Optional title for the session (e.g., first user message or custom name).
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// Number of messages in the session.
    /// </summary>
    public int MessageCount { get; init; }
}

/// <summary>
/// Response model for conversation history retrieval.
/// </summary>
public record ConversationHistoryResponse
{
    /// <summary>
    /// The session ID.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// The messages in this conversation.
    /// </summary>
    public required IReadOnlyList<ChatMessageResponse> Messages { get; init; }
}

/// <summary>
/// A chat message in the conversation.
/// </summary>
public record ChatMessageResponse
{
    /// <summary>
    /// The role of the message sender (user, assistant, system, tool).
    /// </summary>
    public required string Role { get; init; }

    /// <summary>
    /// The content of the message.
    /// </summary>
    public required string Content { get; init; }

    /// <summary>
    /// Optional author name for the message.
    /// </summary>
    public string? AuthorName { get; init; }
}

/// <summary>
/// Response model for reasoning history retrieval.
/// </summary>
public record ReasoningHistoryResponse
{
    /// <summary>
    /// The session ID.
    /// </summary>
    public required string SessionId { get; init; }

    /// <summary>
    /// The reasoning steps for this session.
    /// </summary>
    public required IReadOnlyList<ReasoningStepResponse> Steps { get; init; }
}
