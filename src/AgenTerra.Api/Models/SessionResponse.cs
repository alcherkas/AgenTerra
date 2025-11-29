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
