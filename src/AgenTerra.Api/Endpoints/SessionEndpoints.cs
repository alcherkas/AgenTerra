using AgenTerra.Api.Models;
using AgenTerra.Core.Agent;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.Extensions.AI;

namespace AgenTerra.Api.Endpoints;

/// <summary>
/// Session management endpoints.
/// </summary>
public static class SessionEndpoints
{
    /// <summary>
    /// Maps session endpoints to the application.
    /// </summary>
    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sessions")
            .WithTags("Sessions");

        group.MapGet("/", GetAllSessionsAsync)
            .WithName("GetAllSessions")
            .WithDescription("List all sessions")
            .Produces<SessionListResponse>(StatusCodes.Status200OK);

        group.MapGet("/{sessionId}", GetSessionAsync)
            .WithName("GetSession")
            .WithDescription("Retrieve session state and information")
            .Produces<SessionResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        group.MapDelete("/{sessionId}", DeleteSessionAsync)
            .WithName("DeleteSession")
            .WithDescription("Delete a session and its associated state")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        group.MapGet("/{sessionId}/messages", GetConversationHistoryAsync)
            .WithName("GetConversationHistory")
            .WithDescription("Retrieve conversation history for a session")
            .Produces<ConversationHistoryResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        group.MapGet("/{sessionId}/reasoning", GetReasoningHistoryAsync)
            .WithName("GetReasoningHistory")
            .WithDescription("Retrieve reasoning history for a session")
            .Produces<ReasoningHistoryResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> GetAllSessionsAsync(
        IWorkflowStateStore stateStore,
        CancellationToken cancellationToken)
    {
        var sessionIds = await stateStore.GetAllSessionIdsAsync(cancellationToken);
        var sessions = new List<SessionSummary>();

        foreach (var sessionId in sessionIds)
        {
            var session = await stateStore.GetSessionAsync(sessionId, cancellationToken);
            if (session != null)
            {
                // Try to get message count from session state
                var messageCountKey = $"agent:messages:{sessionId}";
                var messagesJson = await stateStore.GetStateAsync<string>(sessionId, messageCountKey, cancellationToken);
                var messageCount = 0;
                string? title = null;

                if (!string.IsNullOrEmpty(messagesJson))
                {
                    try
                    {
                        var messages = System.Text.Json.JsonSerializer.Deserialize<List<SerializedMessage>>(messagesJson);
                        messageCount = messages?.Count ?? 0;
                        // Use first user message as title
                        title = messages?.FirstOrDefault(m => m.Role == "user")?.Text;
                        if (title != null && title.Length > 100)
                        {
                            title = title[..97] + "...";
                        }
                    }
                    catch
                    {
                        // Ignore deserialization errors
                    }
                }

                sessions.Add(new SessionSummary
                {
                    SessionId = session.SessionId,
                    CreatedAt = session.CreatedAt,
                    UpdatedAt = session.UpdatedAt,
                    Title = title,
                    MessageCount = messageCount
                });
            }
        }

        // Sort by UpdatedAt descending (most recent first)
        sessions = sessions.OrderByDescending(s => s.UpdatedAt).ToList();

        return Results.Ok(new SessionListResponse { Sessions = sessions });
    }

    private static async Task<IResult> GetSessionAsync(
        string sessionId,
        IWorkflowStateStore stateStore,
        CancellationToken cancellationToken)
    {
        var session = await stateStore.GetSessionAsync(sessionId, cancellationToken);
        
        if (session == null)
        {
            return Results.NotFound(new ErrorResponse
            {
                Error = "Session not found",
                Code = "SESSION_NOT_FOUND"
            });
        }

        return Results.Ok(new SessionResponse
        {
            SessionId = session.SessionId,
            State = session.SessionState.ToDictionary(kvp => kvp.Key, kvp => (object?)kvp.Value),
            CreatedAt = session.CreatedAt,
            UpdatedAt = session.UpdatedAt
        });
    }

    private static async Task<IResult> DeleteSessionAsync(
        string sessionId,
        IWorkflowStateStore stateStore,
        CancellationToken cancellationToken)
    {
        var session = await stateStore.GetSessionAsync(sessionId, cancellationToken);
        
        if (session == null)
        {
            return Results.NotFound(new ErrorResponse
            {
                Error = "Session not found",
                Code = "SESSION_NOT_FOUND"
            });
        }

        await stateStore.DeleteSessionAsync(sessionId, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> GetConversationHistoryAsync(
        string sessionId,
        IWorkflowStateStore stateStore,
        CancellationToken cancellationToken)
    {
        var session = await stateStore.GetSessionAsync(sessionId, cancellationToken);
        
        if (session == null)
        {
            return Results.NotFound(new ErrorResponse
            {
                Error = "Session not found",
                Code = "SESSION_NOT_FOUND"
            });
        }

        // Load messages directly from the state store
        var messageKey = $"agent:messages:{sessionId}";
        var messagesJson = await stateStore.GetStateAsync<string>(sessionId, messageKey, cancellationToken);
        
        var messages = new List<ChatMessageResponse>();
        
        if (!string.IsNullOrEmpty(messagesJson))
        {
            try
            {
                var serializedMessages = System.Text.Json.JsonSerializer.Deserialize<List<SerializedMessage>>(messagesJson);
                if (serializedMessages != null)
                {
                    messages = serializedMessages.Select(m => new ChatMessageResponse
                    {
                        Role = m.Role ?? "user",
                        Content = m.Text ?? string.Empty,
                        AuthorName = m.AuthorName
                    }).ToList();
                }
            }
            catch
            {
                // Return empty list on deserialization error
            }
        }

        return Results.Ok(new ConversationHistoryResponse
        {
            SessionId = sessionId,
            Messages = messages
        });
    }

    private static Task<IResult> GetReasoningHistoryAsync(
        string sessionId,
        IReasoningTool reasoningTool,
        CancellationToken cancellationToken)
    {
        var steps = reasoningTool.GetReasoningHistory(sessionId);
        
        // Return empty list if no history (not a 404, as the session might just not have reasoning yet)
        var response = new ReasoningHistoryResponse
        {
            SessionId = sessionId,
            Steps = steps.Select(s => new ReasoningStepResponse
            {
                Type = s.Type,
                Title = s.Title,
                Content = s.Content,
                Confidence = s.Confidence,
                Timestamp = s.Timestamp
            }).ToList()
        };

        return Task.FromResult(Results.Ok(response));
    }

    /// <summary>
    /// Internal class for deserializing stored messages.
    /// Mirrors the format used by WorkflowStateChatMessageStore.
    /// </summary>
    private sealed class SerializedMessage
    {
        [System.Text.Json.Serialization.JsonPropertyName("role")]
        public string? Role { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("text")]
        public string? Text { get; set; }
        
        [System.Text.Json.Serialization.JsonPropertyName("authorName")]
        public string? AuthorName { get; set; }
    }
}
