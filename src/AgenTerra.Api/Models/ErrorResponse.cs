namespace AgenTerra.Api.Models;

/// <summary>
/// Standard error response model.
/// </summary>
public record ErrorResponse
{
    /// <summary>
    /// Error message.
    /// </summary>
    public required string Error { get; init; }

    /// <summary>
    /// Optional detailed error information.
    /// </summary>
    public string? Detail { get; init; }

    /// <summary>
    /// Error code for programmatic handling.
    /// </summary>
    public string? Code { get; init; }
}
