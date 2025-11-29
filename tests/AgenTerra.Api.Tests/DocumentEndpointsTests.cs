using System.Net;
using System.Net.Http.Json;
using System.Text;
using AgenTerra.Api.Models;

namespace AgenTerra.Api.Tests;

public class DocumentEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public DocumentEndpointsTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetSupportedFormats_ReturnsFormats()
    {
        // Act
        var response = await _client.GetAsync("/api/documents/supported-formats");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SupportedFormatsResponse>();
        Assert.NotNull(result);
        Assert.NotEmpty(result.Formats);
        Assert.Contains(result.Formats, f => f.Extension == ".txt");
        Assert.Contains(result.Formats, f => f.Extension == ".pdf");
    }

    [Fact]
    public async Task ReadDocument_WithValidTextFile_ReturnsContent()
    {
        // Arrange
        var content = "Hello, this is a test document.";
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");

        var formContent = new MultipartFormDataContent();
        formContent.Add(fileContent, "file", "test.txt");

        // Act
        var response = await _client.PostAsync("/api/documents/read", formContent);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DocumentReadResponse>();
        Assert.NotNull(result);
        Assert.Equal("test.txt", result.FileName);
        Assert.Equal(content, result.Text);
        Assert.Equal(content.Length, result.CharacterCount);
    }

    [Fact]
    public async Task ReadDocument_WithNoFile_ReturnsBadRequest()
    {
        // Arrange
        var formContent = new MultipartFormDataContent();

        // Act
        var response = await _client.PostAsync("/api/documents/read", formContent);

        // Assert - empty multipart form returns BadRequest
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ReadDocument_WithUnsupportedFileType_ReturnsUnsupportedMediaType()
    {
        // Arrange
        var content = "Some binary content";
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");

        var formContent = new MultipartFormDataContent();
        formContent.Add(fileContent, "file", "test.xyz");

        // Act
        var response = await _client.PostAsync("/api/documents/read", formContent);

        // Assert
        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task ReadDocument_WithMarkdownFile_ReturnsContent()
    {
        // Arrange
        var content = "# Heading\n\nThis is **markdown** content.";
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/markdown");

        var formContent = new MultipartFormDataContent();
        formContent.Add(fileContent, "file", "readme.md");

        // Act
        var response = await _client.PostAsync("/api/documents/read", formContent);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DocumentReadResponse>();
        Assert.NotNull(result);
        Assert.Equal("readme.md", result.FileName);
        Assert.Contains("markdown", result.Text);
    }

    [Fact]
    public async Task ReadDocument_WithTextFile_ReturnsContent()
    {
        // Arrange - plain text file
        var content = "Simple text content for testing.";
        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes(content));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/plain");

        var formContent = new MultipartFormDataContent();
        formContent.Add(fileContent, "file", "data.txt");

        // Act
        var response = await _client.PostAsync("/api/documents/read", formContent);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DocumentReadResponse>();
        Assert.NotNull(result);
        Assert.Contains("text", result.Text);
    }
}
