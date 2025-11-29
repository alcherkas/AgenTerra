using System.ComponentModel;
using AgenTerra.Core.Knowledge;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent.Tools;

/// <summary>
/// Provides AIFunction wrappers for knowledge/document reading capabilities.
/// </summary>
public class KnowledgeToolFunctions
{
    private readonly DocumentReaderFactory _readerFactory;

    /// <summary>
    /// Initializes a new instance of the <see cref="KnowledgeToolFunctions"/> class.
    /// </summary>
    /// <param name="readerFactory">The document reader factory to use.</param>
    public KnowledgeToolFunctions(DocumentReaderFactory readerFactory)
    {
        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
    }

    /// <summary>
    /// Creates AIFunction instances for knowledge tools.
    /// </summary>
    /// <returns>An enumerable of AIFunction instances for document reading.</returns>
    public IEnumerable<AIFunction> GetFunctions()
    {
        yield return AIFunctionFactory.Create(
            ReadDocumentAsync,
            new AIFunctionFactoryOptions
            {
                Name = "read_document",
                Description = "Read and extract text content from a document file. Supports .txt, .md, .markdown, and .pdf files."
            });
    }

    /// <summary>
    /// Reads text content from a document file.
    /// </summary>
    [Description("Read text content from a document file (supports .txt, .md, .pdf)")]
    private async Task<string> ReadDocumentAsync(
        [Description("Full path to the document file to read")] string filePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return "Error: File path is required.";
        }

        if (!_readerFactory.IsSupported(filePath))
        {
            var supported = string.Join(", ", _readerFactory.GetSupportedExtensions());
            return $"Error: Unsupported file type. Supported extensions: {supported}";
        }

        try
        {
            var content = await _readerFactory.ReadDocumentAsync(filePath, cancellationToken);
            
            var result = $"Document: {content.Source}\n" +
                         $"Characters: {content.Text.Length}\n";
            
            if (content.PageCount.HasValue)
            {
                result += $"Pages: {content.PageCount}\n";
            }
            
            result += $"---\n{content.Text}";
            
            return result;
        }
        catch (FileNotFoundException)
        {
            return $"Error: File not found: {filePath}";
        }
        catch (Exception ex)
        {
            return $"Error reading document: {ex.Message}";
        }
    }
}
