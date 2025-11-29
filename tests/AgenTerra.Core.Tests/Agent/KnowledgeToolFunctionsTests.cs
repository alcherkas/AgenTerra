using AgenTerra.Core.Agent.Tools;
using AgenTerra.Core.Knowledge;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Tests.Agent;

public class KnowledgeToolFunctionsTests
{
    /// <summary>
    /// Helper method to create AIFunctionArguments from a dictionary.
    /// </summary>
    private static AIFunctionArguments CreateArgs(Dictionary<string, object?> dict)
    {
        return new AIFunctionArguments(dict);
    }

    [Fact]
    public void Constructor_WithNullReaderFactory_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new KnowledgeToolFunctions(null!));
    }

    [Fact]
    public void GetFunctions_ReturnsOneFunction()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);

        // Act
        var result = functions.GetFunctions().ToList();

        // Assert
        Assert.Single(result);
    }

    [Fact]
    public void GetFunctions_ContainsReadDocumentFunction()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);

        // Act
        var result = functions.GetFunctions().ToList();

        // Assert
        var readDocumentFunction = result.FirstOrDefault(f => f.Name == "read_document");
        Assert.NotNull(readDocumentFunction);
        Assert.Contains("document", readDocumentFunction.Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadDocumentFunction_WithEmptyPath_ReturnsError()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["filePath"] = ""
        });

        // Act
        var result = await readDocumentFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Error", result.ToString());
        Assert.Contains("required", result.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReadDocumentFunction_WithNullPath_ReturnsError()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["filePath"] = null
        });

        // Act
        var result = await readDocumentFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Error", result.ToString());
    }

    [Fact]
    public async Task ReadDocumentFunction_WithUnsupportedExtension_ReturnsError()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["filePath"] = "/path/to/file.xyz"
        });

        // Act
        var result = await readDocumentFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Unsupported file type", result.ToString());
        Assert.Contains("Supported extensions", result.ToString());
    }

    [Fact]
    public async Task ReadDocumentFunction_WithNonExistentFile_ReturnsError()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["filePath"] = "/path/to/nonexistent/file.txt"
        });

        // Act
        var result = await readDocumentFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Error", result.ToString());
    }

    [Fact]
    public async Task ReadDocumentFunction_WithValidTextFile_ReturnsContent()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        // Create a temporary text file
        var tempFile = Path.GetTempFileName();
        var tempTxtFile = Path.ChangeExtension(tempFile, ".txt");
        File.Move(tempFile, tempTxtFile);
        
        try
        {
            await File.WriteAllTextAsync(tempTxtFile, "Hello, World!");

            var arguments = CreateArgs(new Dictionary<string, object?>
            {
                ["filePath"] = tempTxtFile
            });

            // Act
            var result = await readDocumentFunction.InvokeAsync(arguments);

            // Assert
            Assert.NotNull(result);
            Assert.Contains("Hello, World!", result.ToString());
            Assert.Contains("Document:", result.ToString());
            Assert.Contains("Characters:", result.ToString());
        }
        finally
        {
            File.Delete(tempTxtFile);
        }
    }

    [Fact]
    public async Task ReadDocumentFunction_WithValidMarkdownFile_ReturnsContent()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        // Create a temporary markdown file
        var tempFile = Path.GetTempFileName();
        var tempMdFile = Path.ChangeExtension(tempFile, ".md");
        File.Move(tempFile, tempMdFile);
        
        try
        {
            await File.WriteAllTextAsync(tempMdFile, "# Heading\n\nSome content");

            var arguments = CreateArgs(new Dictionary<string, object?>
            {
                ["filePath"] = tempMdFile
            });

            // Act
            var result = await readDocumentFunction.InvokeAsync(arguments);

            // Assert
            Assert.NotNull(result);
            Assert.Contains("# Heading", result.ToString());
            Assert.Contains("Some content", result.ToString());
        }
        finally
        {
            File.Delete(tempMdFile);
        }
    }

    [Fact]
    public void GetFunctions_MultipleCallsReturnSameFunctions()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);

        // Act
        var result1 = functions.GetFunctions().ToList();
        var result2 = functions.GetFunctions().ToList();

        // Assert
        Assert.Equal(result1.Count, result2.Count);
        Assert.Equal(result1.Select(f => f.Name), result2.Select(f => f.Name));
    }

    [Fact]
    public void ReadDocumentFunction_HasCorrectJsonSchema()
    {
        // Arrange
        var readerFactory = new DocumentReaderFactory();
        var functions = new KnowledgeToolFunctions(readerFactory);
        var readDocumentFunction = functions.GetFunctions().First();

        // Act & Assert - JsonSchema should have some content
        Assert.True(readDocumentFunction.JsonSchema.ValueKind != System.Text.Json.JsonValueKind.Undefined);
    }
}
