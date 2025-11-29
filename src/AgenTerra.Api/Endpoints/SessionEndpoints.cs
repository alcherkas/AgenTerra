using AgenTerra.Api.Models;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;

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

        group.MapGet("/{sessionId}/reasoning", GetReasoningHistoryAsync)
            .WithName("GetReasoningHistory")
            .WithDescription("Retrieve reasoning history for a session")
            .Produces<ReasoningHistoryResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status404NotFound);

        return app;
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
}
