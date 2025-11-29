namespace AgenTerra.Api.Models;

/// <summary>
/// Health check response model.
/// </summary>
public record HealthResponse
{
    /// <summary>
    /// Health status (healthy, degraded, unhealthy).
    /// </summary>
    public required string Status { get; init; }

    /// <summary>
    /// Current timestamp.
    /// </summary>
    public required DateTime Timestamp { get; init; }

    /// <summary>
    /// API version.
    /// </summary>
    public required string Version { get; init; }
}

/// <summary>
/// API information response model.
/// </summary>
public record InfoResponse
{
    /// <summary>
    /// Application name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// API version.
    /// </summary>
    public required string Version { get; init; }

    /// <summary>
    /// Available features.
    /// </summary>
    public required FeaturesInfo Features { get; init; }

    /// <summary>
    /// The configured LLM provider (openai, ollama).
    /// </summary>
    public string? LlmProvider { get; init; }

    /// <summary>
    /// The configured LLM model.
    /// </summary>
    public string? LlmModel { get; init; }
}

/// <summary>
/// Information about available features.
/// </summary>
public record FeaturesInfo
{
    /// <summary>
    /// Whether reasoning tools are available.
    /// </summary>
    public bool Reasoning { get; init; }

    /// <summary>
    /// Whether document reading is available.
    /// </summary>
    public bool DocumentReading { get; init; }

    /// <summary>
    /// Whether session state management is available.
    /// </summary>
    public bool SessionState { get; init; }
}
