using AgenTerra.Core.Agent.Tools;
using AgenTerra.Core.Reasoning;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Tests.Agent;

public class ReasoningToolFunctionsTests
{
    /// <summary>
    /// Helper method to create AIFunctionArguments from a dictionary.
    /// </summary>
    private static AIFunctionArguments CreateArgs(Dictionary<string, object?> dict)
    {
        return new AIFunctionArguments(dict);
    }

    [Fact]
    public void Constructor_WithNullReasoningTool_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new ReasoningToolFunctions(null!, "session-id"));
    }

    [Fact]
    public void Constructor_WithNullSessionId_ThrowsArgumentNullException()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new ReasoningToolFunctions(reasoningTool, null!));
    }

    [Fact]
    public void GetFunctions_ReturnsTwoFunctions()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var functions = new ReasoningToolFunctions(reasoningTool, "test-session");

        // Act
        var result = functions.GetFunctions().ToList();

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void GetFunctions_ContainsThinkFunction()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var functions = new ReasoningToolFunctions(reasoningTool, "test-session");

        // Act
        var result = functions.GetFunctions().ToList();

        // Assert
        var thinkFunction = result.FirstOrDefault(f => f.Name == "think");
        Assert.NotNull(thinkFunction);
        Assert.Contains("reasoning", thinkFunction.Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetFunctions_ContainsAnalyzeFunction()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var functions = new ReasoningToolFunctions(reasoningTool, "test-session");

        // Act
        var result = functions.GetFunctions().ToList();

        // Assert
        var analyzeFunction = result.FirstOrDefault(f => f.Name == "analyze");
        Assert.NotNull(analyzeFunction);
        Assert.Contains("analyze", analyzeFunction.Description, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ThinkFunction_WhenInvoked_RecordsReasoningStep()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var sessionId = "test-session";
        var functions = new ReasoningToolFunctions(reasoningTool, sessionId);
        var thinkFunction = functions.GetFunctions().First(f => f.Name == "think");

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["title"] = "Test Title",
            ["thought"] = "Test thought content",
            ["confidence"] = 0.9
        });

        // Act
        var result = await thinkFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        var history = reasoningTool.GetReasoningHistory(sessionId);
        Assert.Single(history);
        Assert.Equal("think", history[0].Type);
        Assert.Equal("Test Title", history[0].Title);
    }

    [Fact]
    public async Task AnalyzeFunction_WhenInvoked_RecordsReasoningStep()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var sessionId = "test-session";
        var functions = new ReasoningToolFunctions(reasoningTool, sessionId);
        var analyzeFunction = functions.GetFunctions().First(f => f.Name == "analyze");

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["title"] = "Test Analysis",
            ["result"] = "Test result",
            ["analysis"] = "Test analysis content",
            ["nextAction"] = "Continue",
            ["confidence"] = 0.85
        });

        // Act
        var result = await analyzeFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        var history = reasoningTool.GetReasoningHistory(sessionId);
        Assert.Single(history);
        Assert.Equal("analyze", history[0].Type);
        Assert.Equal("Test Analysis", history[0].Title);
    }

    [Fact]
    public async Task AnalyzeFunction_WithFinalAnswer_ParsesNextActionCorrectly()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var sessionId = "test-session";
        var functions = new ReasoningToolFunctions(reasoningTool, sessionId);
        var analyzeFunction = functions.GetFunctions().First(f => f.Name == "analyze");

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["title"] = "Final",
            ["result"] = "Result",
            ["analysis"] = "Analysis",
            ["nextAction"] = "FinalAnswer"
        });

        // Act
        var result = await analyzeFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("FinalAnswer", result.ToString());
    }

    [Fact]
    public async Task AnalyzeFunction_WithValidate_ParsesNextActionCorrectly()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var sessionId = "test-session";
        var functions = new ReasoningToolFunctions(reasoningTool, sessionId);
        var analyzeFunction = functions.GetFunctions().First(f => f.Name == "analyze");

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["title"] = "Validation",
            ["result"] = "Result",
            ["analysis"] = "Analysis",
            ["nextAction"] = "Validate"
        });

        // Act
        var result = await analyzeFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Validate", result.ToString());
    }

    [Fact]
    public async Task ThinkFunction_WithOptionalAction_IncludesAction()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var sessionId = "test-session";
        var functions = new ReasoningToolFunctions(reasoningTool, sessionId);
        var thinkFunction = functions.GetFunctions().First(f => f.Name == "think");

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["title"] = "Test",
            ["thought"] = "Test thought",
            ["action"] = "Next step to take"
        });

        // Act
        var result = await thinkFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.Contains("Next step to take", result.ToString());
    }

    [Fact]
    public async Task ThinkFunction_WithoutOptionalAction_Succeeds()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var sessionId = "test-session";
        var functions = new ReasoningToolFunctions(reasoningTool, sessionId);
        var thinkFunction = functions.GetFunctions().First(f => f.Name == "think");

        var arguments = CreateArgs(new Dictionary<string, object?>
        {
            ["title"] = "Test",
            ["thought"] = "Test thought"
        });

        // Act
        var result = await thinkFunction.InvokeAsync(arguments);

        // Assert
        Assert.NotNull(result);
        Assert.DoesNotContain("Action:", result.ToString());
    }

    [Fact]
    public void GetFunctions_MultipleCallsReturnSameFunctions()
    {
        // Arrange
        using var reasoningTool = new ReasoningTool();
        var functions = new ReasoningToolFunctions(reasoningTool, "test-session");

        // Act
        var result1 = functions.GetFunctions().ToList();
        var result2 = functions.GetFunctions().ToList();

        // Assert
        Assert.Equal(result1.Count, result2.Count);
        Assert.Equal(result1.Select(f => f.Name), result2.Select(f => f.Name));
    }
}
