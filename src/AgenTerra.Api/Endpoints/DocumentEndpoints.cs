using AgenTerra.Api.Models;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Knowledge.Models;

namespace AgenTerra.Api.Endpoints;

/// <summary>
/// Document reading endpoints.
/// </summary>
public static class DocumentEndpoints
{
    private static readonly Dictionary<string, string> FormatDescriptions = new()
    {
        { ".txt", "Plain text files" },
        { ".md", "Markdown files" },
        { ".markdown", "Markdown files" },
        { ".pdf", "PDF documents" }
    };

    /// <summary>
    /// Maps document endpoints to the application.
    /// </summary>
    public static IEndpointRouteBuilder MapDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents")
            .WithTags("Documents");

        group.MapPost("/read", ReadDocumentAsync)
            .WithName("ReadDocument")
            .WithDescription("Upload and extract content from a document")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<DocumentReadResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status415UnsupportedMediaType)
            .DisableAntiforgery();

        group.MapGet("/supported-formats", GetSupportedFormats)
            .WithName("GetSupportedFormats")
            .WithDescription("List supported document formats")
            .Produces<SupportedFormatsResponse>(StatusCodes.Status200OK);

        return app;
    }

    private static async Task<IResult> ReadDocumentAsync(
        IFormFile? file,
        DocumentReaderFactory readerFactory,
        CancellationToken cancellationToken)
    {
        if (file == null || file.Length == 0)
        {
            return Results.BadRequest(new ErrorResponse
            {
                Error = "No file provided",
                Code = "NO_FILE"
            });
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        
        if (!readerFactory.IsSupported(extension))
        {
            return Results.Problem(
                detail: $"File type '{extension}' is not supported. Supported formats: {string.Join(", ", readerFactory.GetSupportedExtensions())}",
                statusCode: StatusCodes.Status415UnsupportedMediaType,
                title: "Unsupported file type");
        }

        try
        {
            var reader = readerFactory.GetReader(extension)!;
            
            // Create temp file to process (readers expect file path)
            var tempPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");
            try
            {
                await using (var stream = File.Create(tempPath))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }

                var content = await reader.ReadAsync(tempPath, cancellationToken);

                return Results.Ok(new DocumentReadResponse
                {
                    FileName = file.FileName,
                    Text = content.Text,
                    Source = content.Source,
                    FileSizeBytes = content.FileSizeBytes ?? file.Length,
                    CharacterCount = content.Text.Length,
                    PageCount = content.PageCount,
                    Metadata = content.Metadata.Count > 0 ? content.Metadata : null
                });
            }
            finally
            {
                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }
            }
        }
        catch (DocumentReadException ex)
        {
            return Results.BadRequest(new ErrorResponse
            {
                Error = "Failed to read document",
                Detail = ex.Message,
                Code = "DOCUMENT_READ_ERROR"
            });
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Document processing error");
        }
    }

    private static IResult GetSupportedFormats(DocumentReaderFactory readerFactory)
    {
        var extensions = readerFactory.GetSupportedExtensions();
        var formats = extensions.Select(ext => new SupportedFormat
        {
            Extension = ext,
            Description = FormatDescriptions.TryGetValue(ext, out var desc) ? desc : $"{ext.TrimStart('.')} files"
        }).ToList();

        return Results.Ok(new SupportedFormatsResponse
        {
            Formats = formats
        });
    }
}
