using System.Net;
using System.Net.Http.Json;
using AgenTerra.Api.Models;
using Microsoft.Extensions.AI;
using NSubstitute;
using ChatResponse = Microsoft.Extensions.AI.ChatResponse;

namespace AgenTerra.Api.Tests;

public class AgentEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public AgentEndpointsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Chat_WithValidMessage_ReturnsResponse()
    {
        // Arrange
        var request = new ChatRequest { Message = "Hello" };
        
        var chatResponse = new ChatResponse
        {
            Messages = [new ChatMessage(ChatRole.Assistant, "Hello! How can I help you?")]
        };
        
        _factory.MockChatClient
            .GetResponseAsync(
                Arg.Any<IEnumerable<ChatMessage>>(),
                Arg.Any<ChatOptions?>(),
                Arg.Any<CancellationToken>())
            .Returns(chatResponse);

        _factory.MockReasoningTool
            .GetReasoningHistory(Arg.Any<string>())
            .Returns([]);

        // Act
        var response = await _client.PostAsJsonAsync("/api/agent/chat", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AgentChatResponse>();
        Assert.NotNull(result);
        Assert.NotEmpty(result.Response);
        Assert.NotNull(result.SessionId);
    }

    [Fact]
    public async Task Chat_WithEmptyMessage_ReturnsBadRequest()
    {
        // Arrange
        var request = new ChatRequest { Message = "" };

        // Act
        var response = await _client.PostAsJsonAsync("/api/agent/chat", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("INVALID_REQUEST", error.Code);
    }

    [Fact]
    public async Task Chat_WithSessionId_UsesProvidedSessionId()
    {
        // Arrange
        var sessionId = "test-session-123";
        var request = new ChatRequest { Message = "Hello", SessionId = sessionId };
        
        var chatResponse = new ChatResponse
        {
            Messages = [new ChatMessage(ChatRole.Assistant, "Hi there!")]
        };
        
        _factory.MockChatClient
            .GetResponseAsync(
                Arg.Any<IEnumerable<ChatMessage>>(),
                Arg.Any<ChatOptions?>(),
                Arg.Any<CancellationToken>())
            .Returns(chatResponse);

        _factory.MockReasoningTool
            .GetReasoningHistory(sessionId)
            .Returns([]);

        // Act
        var response = await _client.PostAsJsonAsync("/api/agent/chat", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AgentChatResponse>();
        Assert.NotNull(result);
        Assert.Equal(sessionId, result.SessionId);
    }

    [Fact]
    public async Task Chat_WithoutSessionId_GeneratesNewSessionId()
    {
        // Arrange
        var request = new ChatRequest { Message = "Hello" };
        
        var chatResponse = new ChatResponse
        {
            Messages = [new ChatMessage(ChatRole.Assistant, "Hi!")]
        };
        
        _factory.MockChatClient
            .GetResponseAsync(
                Arg.Any<IEnumerable<ChatMessage>>(),
                Arg.Any<ChatOptions?>(),
                Arg.Any<CancellationToken>())
            .Returns(chatResponse);

        _factory.MockReasoningTool
            .GetReasoningHistory(Arg.Any<string>())
            .Returns([]);

        // Act
        var response = await _client.PostAsJsonAsync("/api/agent/chat", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<AgentChatResponse>();
        Assert.NotNull(result);
        Assert.NotNull(result.SessionId);
        Assert.True(Guid.TryParse(result.SessionId, out _), "SessionId should be a valid GUID");
    }
}
