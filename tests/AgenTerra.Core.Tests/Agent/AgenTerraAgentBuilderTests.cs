using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Tests.Agent;

public class AgenTerraAgentBuilderTests
{
    [Fact]
    public void Build_WithoutChatClient_ThrowsInvalidOperationException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build());
        Assert.Contains("ChatClient is required", exception.Message);
    }

    [Fact]
    public void Build_WithChatClient_CreatesAgent()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.NotNull(agent);
        Assert.Equal("AgenTerra Assistant", agent.Name); // Default name
    }

    [Fact]
    public void Build_WithName_SetsAgentName()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithName("Test Agent");

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Equal("Test Agent", agent.Name);
    }

    [Fact]
    public void Build_WithSessionId_SetsSessionId()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var expectedSessionId = "my-session-123";
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithSessionId(expectedSessionId);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Equal(expectedSessionId, agent.SessionId);
    }

    [Fact]
    public void Build_WithoutSessionId_GeneratesSessionId()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.NotNull(agent.SessionId);
        Assert.NotEmpty(agent.SessionId);
        Assert.True(Guid.TryParse(agent.SessionId, out _));
    }

    [Fact]
    public void Build_WithReasoningTools_AddsReasoningFunctions()
    {
        // Arrange
        var chatClient = new MockChatClient();
        using var reasoningTool = new ReasoningTool();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithReasoningTools(reasoningTool);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Contains(agent.Tools, t => t.Name == "think");
        Assert.Contains(agent.Tools, t => t.Name == "analyze");
    }

    [Fact]
    public void Build_WithKnowledgeTools_AddsKnowledgeFunctions()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var readerFactory = new DocumentReaderFactory();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithKnowledgeTools(readerFactory);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Contains(agent.Tools, t => t.Name == "read_document");
    }

    [Fact]
    public void Build_WithAllTools_AddsAllFunctions()
    {
        // Arrange
        var chatClient = new MockChatClient();
        using var reasoningTool = new ReasoningTool();
        var readerFactory = new DocumentReaderFactory();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithReasoningTools(reasoningTool)
            .WithKnowledgeTools(readerFactory);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Equal(3, agent.Tools.Count);
        Assert.Contains(agent.Tools, t => t.Name == "think");
        Assert.Contains(agent.Tools, t => t.Name == "analyze");
        Assert.Contains(agent.Tools, t => t.Name == "read_document");
    }

    [Fact]
    public void Build_WithCustomTool_AddsCustomTool()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var customTool = AIFunctionFactory.Create(() => "custom result", "custom_tool", "A custom tool");
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithTool(customTool);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Contains(agent.Tools, t => t.Name == "custom_tool");
    }

    [Fact]
    public void Build_WithMultipleCustomTools_AddsAllCustomTools()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var tools = new[]
        {
            AIFunctionFactory.Create(() => "result1", "tool1", "Tool 1"),
            AIFunctionFactory.Create(() => "result2", "tool2", "Tool 2")
        };
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithTools(tools);

        // Act
        var agent = builder.Build();

        // Assert
        Assert.Contains(agent.Tools, t => t.Name == "tool1");
        Assert.Contains(agent.Tools, t => t.Name == "tool2");
    }

    [Fact]
    public void WithChatClient_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithChatClient(null!));
    }

    [Fact]
    public void WithName_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithName(null!));
    }

    [Fact]
    public void WithSessionId_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithSessionId(null!));
    }

    [Fact]
    public void WithReasoningTools_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithReasoningTools(null!));
    }

    [Fact]
    public void WithKnowledgeTools_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithKnowledgeTools(null!));
    }

    [Fact]
    public void WithTool_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithTool(null!));
    }

    [Fact]
    public void WithTools_WithNull_ThrowsArgumentNullException()
    {
        // Arrange
        var builder = new AgenTerraAgentBuilder();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => builder.WithTools(null!));
    }

    [Fact]
    public void Builder_SupportsMethodChaining()
    {
        // Arrange
        var chatClient = new MockChatClient();
        using var reasoningTool = new ReasoningTool();
        var readerFactory = new DocumentReaderFactory();

        // Act - should compile and work with method chaining
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithName("Test Agent")
            .WithSessionId("session-123")
            .WithInstructions("Test instructions")
            .WithReasoningTools(reasoningTool)
            .WithKnowledgeTools(readerFactory)
            .Build();

        // Assert
        Assert.NotNull(agent);
        Assert.Equal("Test Agent", agent.Name);
        Assert.Equal("session-123", agent.SessionId);
    }

    [Fact]
    public async Task WithDefaultInstructions_SetsDefaultInstructions()
    {
        // Arrange
        var chatClient = new MockChatClient();
        using var stateStore = new InMemoryWorkflowStateStore();
        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithDefaultInstructions()
            .WithStateStore(stateStore);

        // Act
        var agent = builder.Build();
        
        // The default instructions should be configured in the underlying ChatClientAgent
        // We verify the agent is built successfully and has the expected name
        Assert.NotNull(agent);
        Assert.Equal("AgenTerra Assistant", agent.Name);
    }

    /// <summary>
    /// A simple mock implementation of IChatClient for testing.
    /// </summary>
    private class MockChatClient : IChatClient
    {
        public ChatClientMetadata Metadata => new("MockProvider", null, "mock-model");

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Mock response")));
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
        {
            return null;
        }

        public void Dispose()
        {
        }
    }
}
