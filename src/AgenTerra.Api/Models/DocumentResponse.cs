namespace AgenTerra.Api.Models;

/// <summary>
/// Response model for document reading.
/// </summary>
public record DocumentReadResponse
{
    /// <summary>
    /// The name of the uploaded file.
    /// </summary>
    public required string FileName { get; init; }

    /// <summary>
    /// The extracted text content.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// The source path or identifier.
    /// </summary>
    public required string Source { get; init; }

    /// <summary>
    /// File size in bytes.
    /// </summary>
    public long? FileSizeBytes { get; init; }

    /// <summary>
    /// Number of characters in extracted text.
    /// </summary>
    public int CharacterCount { get; init; }

    /// <summary>
    /// Number of pages (for PDFs).
    /// </summary>
    public int? PageCount { get; init; }

    /// <summary>
    /// Additional metadata from the document.
    /// </summary>
    public Dictionary<string, object>? Metadata { get; init; }
}

/// <summary>
/// Information about a supported document format.
/// </summary>
public record SupportedFormat
{
    /// <summary>
    /// The file extension (e.g., ".txt", ".pdf").
    /// </summary>
    public required string Extension { get; init; }

    /// <summary>
    /// Description of the format.
    /// </summary>
    public required string Description { get; init; }
}

/// <summary>
/// Response model for supported formats endpoint.
/// </summary>
public record SupportedFormatsResponse
{
    /// <summary>
    /// List of supported document formats.
    /// </summary>
    public required IReadOnlyList<SupportedFormat> Formats { get; init; }
}
