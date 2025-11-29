using AgenTerra.Api.Models;
using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using Microsoft.Extensions.AI;
using ChatResponse = Microsoft.Extensions.AI.ChatResponse;

namespace AgenTerra.Api.Endpoints;

/// <summary>
/// Agent chat endpoints.
/// </summary>
public static class AgentEndpoints
{
    /// <summary>
    /// Maps agent endpoints to the application.
    /// </summary>
    public static IEndpointRouteBuilder MapAgentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/agent")
            .WithTags("Agent");

        group.MapPost("/chat", ChatAsync)
            .WithName("Chat")
            .WithDescription("Send a message to the agent and receive a response")
            .Produces<AgentChatResponse>(StatusCodes.Status200OK)
            .Produces<ErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);

        return app;
    }

    private static async Task<IResult> ChatAsync(
        ChatRequest request,
        Func<string?, string?, IChatClient, AgenTerraAgent> agentFactory,
        IChatClient chatClient,
        IReasoningTool reasoningTool,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Message))
        {
            return Results.BadRequest(new ErrorResponse
            {
                Error = "Message is required",
                Code = "INVALID_REQUEST"
            });
        }

        try
        {
            var sessionId = request.SessionId ?? Guid.NewGuid().ToString();
            var agent = agentFactory(sessionId, request.SystemPrompt, chatClient);
            
            // Get reasoning history before chat
            var stepsBefore = reasoningTool.GetReasoningHistory(sessionId);
            var stepsBeforeCount = stepsBefore.Count;

            var response = await agent.ChatAsync(request.Message, cancellationToken);

            // Get reasoning history after chat
            var stepsAfter = reasoningTool.GetReasoningHistory(sessionId);
            var newSteps = stepsAfter.Skip(stepsBeforeCount).ToList();

            // Determine which tools were used
            var toolsUsed = new List<string>();
            if (newSteps.Any(s => s.Type == "think"))
                toolsUsed.Add("think");
            if (newSteps.Any(s => s.Type == "analyze"))
                toolsUsed.Add("analyze");

            return Results.Ok(new AgentChatResponse
            {
                Response = response,
                SessionId = sessionId,
                ReasoningSteps = newSteps.Count > 0
                    ? newSteps.Select(s => new ReasoningStepResponse
                    {
                        Type = s.Type,
                        Title = s.Title,
                        Content = s.Content,
                        Confidence = s.Confidence,
                        Timestamp = s.Timestamp
                    }).ToList()
                    : null,
                ToolsUsed = toolsUsed.Count > 0 ? toolsUsed : null
            });
        }
        catch (OperationCanceledException)
        {
            return Results.StatusCode(StatusCodes.Status499ClientClosedRequest);
        }
        catch (Exception ex)
        {
            return Results.Problem(
                detail: ex.Message,
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Agent processing error");
        }
    }
}
