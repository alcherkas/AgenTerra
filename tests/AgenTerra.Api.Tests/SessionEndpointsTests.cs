using System.Net;
using System.Net.Http.Json;
using AgenTerra.Api.Models;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State.Models;
using NSubstitute;

namespace AgenTerra.Api.Tests;

public class SessionEndpointsTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebApplicationFactory _factory;

    public SessionEndpointsTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAllSessions_ReturnsSessionList()
    {
        // Arrange
        var sessionIds = new List<string> { "session-1", "session-2" };
        var session1 = new WorkflowSession
        {
            SessionId = "session-1",
            SessionState = new Dictionary<string, object>(),
            CreatedAt = DateTime.UtcNow.AddHours(-2),
            UpdatedAt = DateTime.UtcNow.AddMinutes(-30)
        };
        var session2 = new WorkflowSession
        {
            SessionId = "session-2",
            SessionState = new Dictionary<string, object>(),
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            UpdatedAt = DateTime.UtcNow
        };

        _factory.MockStateStore
            .GetAllSessionIdsAsync(Arg.Any<CancellationToken>())
            .Returns(sessionIds);
        _factory.MockStateStore
            .GetSessionAsync("session-1", Arg.Any<CancellationToken>())
            .Returns(session1);
        _factory.MockStateStore
            .GetSessionAsync("session-2", Arg.Any<CancellationToken>())
            .Returns(session2);
        _factory.MockStateStore
            .GetStateAsync<string>(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((string?)null);

        // Act
        var response = await _client.GetAsync("/api/sessions");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SessionListResponse>();
        Assert.NotNull(result);
        Assert.Equal(2, result.Sessions.Count);
        // Should be sorted by UpdatedAt descending
        Assert.Equal("session-2", result.Sessions[0].SessionId);
        Assert.Equal("session-1", result.Sessions[1].SessionId);
    }

    [Fact]
    public async Task GetAllSessions_WithNoSessions_ReturnsEmptyList()
    {
        // Arrange
        _factory.MockStateStore
            .GetAllSessionIdsAsync(Arg.Any<CancellationToken>())
            .Returns(new List<string>());

        // Act
        var response = await _client.GetAsync("/api/sessions");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SessionListResponse>();
        Assert.NotNull(result);
        Assert.Empty(result.Sessions);
    }

    [Fact]
    public async Task GetAllSessions_WithMessages_ExtractsTitleFromFirstUserMessage()
    {
        // Arrange
        var sessionId = "session-with-messages";
        var sessionIds = new List<string> { sessionId };
        var session = new WorkflowSession
        {
            SessionId = sessionId,
            SessionState = new Dictionary<string, object>(),
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            UpdatedAt = DateTime.UtcNow
        };
        var messagesJson = "[{\"role\":\"user\",\"text\":\"Hello, how are you?\"},{\"role\":\"assistant\",\"text\":\"I am doing well!\"}]";

        _factory.MockStateStore
            .GetAllSessionIdsAsync(Arg.Any<CancellationToken>())
            .Returns(sessionIds);
        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns(session);
        _factory.MockStateStore
            .GetStateAsync<string>(sessionId, $"agent:messages:{sessionId}", Arg.Any<CancellationToken>())
            .Returns(messagesJson);

        // Act
        var response = await _client.GetAsync("/api/sessions");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SessionListResponse>();
        Assert.NotNull(result);
        Assert.Single(result.Sessions);
        Assert.Equal("Hello, how are you?", result.Sessions[0].Title);
        Assert.Equal(2, result.Sessions[0].MessageCount);
    }

    [Fact]
    public async Task GetSession_WithExistingSession_ReturnsSession()
    {
        // Arrange
        var sessionId = "existing-session";
        var session = new WorkflowSession
        {
            SessionId = sessionId,
            SessionState = new Dictionary<string, object> { ["key"] = "value" },
            CreatedAt = DateTime.UtcNow.AddMinutes(-10),
            UpdatedAt = DateTime.UtcNow
        };

        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns(session);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(result);
        Assert.Equal(sessionId, result.SessionId);
        Assert.NotNull(result.State);
    }

    [Fact]
    public async Task GetSession_WithNonExistentSession_ReturnsNotFound()
    {
        // Arrange
        var sessionId = "non-existent";
        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns((WorkflowSession?)null);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("SESSION_NOT_FOUND", error.Code);
    }

    [Fact]
    public async Task DeleteSession_WithExistingSession_ReturnsNoContent()
    {
        // Arrange
        var sessionId = "session-to-delete";
        var session = new WorkflowSession
        {
            SessionId = sessionId,
            SessionState = new Dictionary<string, object>()
        };

        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns(session);

        // Act
        var response = await _client.DeleteAsync($"/api/sessions/{sessionId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await _factory.MockStateStore.Received(1)
            .DeleteSessionAsync(sessionId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task DeleteSession_WithNonExistentSession_ReturnsNotFound()
    {
        // Arrange
        var sessionId = "non-existent";
        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns((WorkflowSession?)null);

        // Act
        var response = await _client.DeleteAsync($"/api/sessions/{sessionId}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetConversationHistory_WithExistingSession_ReturnsMessages()
    {
        // Arrange
        var sessionId = "chat-session";
        var session = new WorkflowSession
        {
            SessionId = sessionId,
            SessionState = new Dictionary<string, object>(),
            CreatedAt = DateTime.UtcNow.AddHours(-1),
            UpdatedAt = DateTime.UtcNow
        };
        var messagesJson = "[{\"role\":\"user\",\"text\":\"Hello\"},{\"role\":\"assistant\",\"text\":\"Hi there!\"}]";

        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns(session);
        _factory.MockStateStore
            .GetStateAsync<string>(sessionId, $"agent:messages:{sessionId}", Arg.Any<CancellationToken>())
            .Returns(messagesJson);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}/messages");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ConversationHistoryResponse>();
        Assert.NotNull(result);
        Assert.Equal(sessionId, result.SessionId);
        Assert.Equal(2, result.Messages.Count);
        Assert.Equal("user", result.Messages[0].Role);
        Assert.Equal("Hello", result.Messages[0].Content);
        Assert.Equal("assistant", result.Messages[1].Role);
        Assert.Equal("Hi there!", result.Messages[1].Content);
    }

    [Fact]
    public async Task GetConversationHistory_WithNoMessages_ReturnsEmptyList()
    {
        // Arrange
        var sessionId = "empty-chat-session";
        var session = new WorkflowSession
        {
            SessionId = sessionId,
            SessionState = new Dictionary<string, object>(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns(session);
        _factory.MockStateStore
            .GetStateAsync<string>(sessionId, $"agent:messages:{sessionId}", Arg.Any<CancellationToken>())
            .Returns((string?)null);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}/messages");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ConversationHistoryResponse>();
        Assert.NotNull(result);
        Assert.Equal(sessionId, result.SessionId);
        Assert.Empty(result.Messages);
    }

    [Fact]
    public async Task GetConversationHistory_WithNonExistentSession_ReturnsNotFound()
    {
        // Arrange
        var sessionId = "non-existent-chat";
        _factory.MockStateStore
            .GetSessionAsync(sessionId, Arg.Any<CancellationToken>())
            .Returns((WorkflowSession?)null);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}/messages");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("SESSION_NOT_FOUND", error.Code);
    }

    [Fact]
    public async Task GetReasoningHistory_ReturnsSteps()
    {
        // Arrange
        var sessionId = "reasoning-session";
        var steps = new List<ReasoningStep>
        {
            new()
            {
                Type = "think",
                Title = "Initial thought",
                Content = "Thinking about the problem",
                Confidence = 0.8,
                Timestamp = DateTime.UtcNow.AddMinutes(-5)
            },
            new()
            {
                Type = "analyze",
                Title = "Analysis",
                Content = "Analyzing the results",
                Confidence = 0.9,
                Timestamp = DateTime.UtcNow
            }
        };

        _factory.MockReasoningTool
            .GetReasoningHistory(sessionId)
            .Returns(steps);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}/reasoning");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ReasoningHistoryResponse>();
        Assert.NotNull(result);
        Assert.Equal(sessionId, result.SessionId);
        Assert.Equal(2, result.Steps.Count);
        Assert.Equal("think", result.Steps[0].Type);
        Assert.Equal("analyze", result.Steps[1].Type);
    }

    [Fact]
    public async Task GetReasoningHistory_WithNoSteps_ReturnsEmptyList()
    {
        // Arrange
        var sessionId = "empty-session";
        _factory.MockReasoningTool
            .GetReasoningHistory(sessionId)
            .Returns([]);

        // Act
        var response = await _client.GetAsync($"/api/sessions/{sessionId}/reasoning");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ReasoningHistoryResponse>();
        Assert.NotNull(result);
        Assert.Empty(result.Steps);
    }
}
