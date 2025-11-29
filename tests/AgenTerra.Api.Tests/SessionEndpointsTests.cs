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
    public async Task GetSession_WithExistingSession_ReturnsSession()
    {
        // Arrange
        var sessionId = "existing-session";
        var session = new WorkflowSession
        {
            SessionId = sessionId,
            SessionState = new Dictionary<string, object?> { ["key"] = "value" },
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
            SessionState = new Dictionary<string, object?>()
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
