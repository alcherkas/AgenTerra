using System.ComponentModel;
using AgenTerra.Core.Reasoning;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent.Tools;

/// <summary>
/// Provides AIFunction wrappers for reasoning capabilities.
/// </summary>
public class ReasoningToolFunctions
{
    private readonly IReasoningTool _reasoningTool;
    private readonly string _sessionId;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReasoningToolFunctions"/> class.
    /// </summary>
    /// <param name="reasoningTool">The reasoning tool to wrap.</param>
    /// <param name="sessionId">The session ID for the reasoning context.</param>
    public ReasoningToolFunctions(IReasoningTool reasoningTool, string sessionId)
    {
        _reasoningTool = reasoningTool ?? throw new ArgumentNullException(nameof(reasoningTool));
        _sessionId = sessionId ?? throw new ArgumentNullException(nameof(sessionId));
    }

    /// <summary>
    /// Creates AIFunction instances for reasoning tools.
    /// </summary>
    /// <returns>An enumerable of AIFunction instances for think and analyze tools.</returns>
    public IEnumerable<AIFunction> GetFunctions()
    {
        yield return AIFunctionFactory.Create(
            ThinkAsync,
            new AIFunctionFactoryOptions
            {
                Name = "think",
                Description = "Record a thinking step for step-by-step reasoning. Use this to break down complex problems, identify key components, and plan your approach."
            });

        yield return AIFunctionFactory.Create(
            AnalyzeAsync,
            new AIFunctionFactoryOptions
            {
                Name = "analyze",
                Description = "Analyze results and determine next steps. Use this after thinking or tool calls to evaluate progress and decide on the next action."
            });
    }

    /// <summary>
    /// Records a thinking step with your reasoning process.
    /// </summary>
    [Description("Record a thinking step with your reasoning process")]
    private async Task<string> ThinkAsync(
        [Description("Brief title for this thinking step (e.g., 'Problem Analysis', 'Solution Planning')")] string title,
        [Description("Your detailed thought process explaining your reasoning")] string thought,
        [Description("Optional: planned action based on this thought")] string? action = null,
        [Description("Confidence level from 0.0 to 1.0 (default: 0.8)")] double confidence = 0.8,
        CancellationToken cancellationToken = default)
    {
        var input = new ThinkInput(_sessionId, title, thought, action, confidence);
        return await _reasoningTool.ThinkAsync(input, cancellationToken);
    }

    /// <summary>
    /// Analyzes results and decides next action.
    /// </summary>
    [Description("Analyze results and decide next action")]
    private async Task<string> AnalyzeAsync(
        [Description("Brief title for this analysis step (e.g., 'Result Evaluation', 'Solution Assessment')")] string title,
        [Description("The result or observation being analyzed")] string result,
        [Description("Your analysis of the result and what it means")] string analysis,
        [Description("Next action: 'Continue' for more steps, 'Validate' to verify reasoning, or 'FinalAnswer' when done")] string nextAction = "Continue",
        [Description("Confidence level from 0.0 to 1.0 (default: 0.8)")] double confidence = 0.8,
        CancellationToken cancellationToken = default)
    {
        var parsedNextAction = ParseNextAction(nextAction);
        var input = new AnalyzeInput(_sessionId, title, result, analysis, parsedNextAction, confidence);
        return await _reasoningTool.AnalyzeAsync(input, cancellationToken);
    }

    /// <summary>
    /// Parses a string to NextAction enum, with case-insensitive matching.
    /// </summary>
    private static NextAction ParseNextAction(string value)
    {
        return value?.ToLowerInvariant() switch
        {
            "continue" => NextAction.Continue,
            "validate" => NextAction.Validate,
            "finalanswer" or "final_answer" or "final" => NextAction.FinalAnswer,
            _ => NextAction.Continue
        };
    }
}
