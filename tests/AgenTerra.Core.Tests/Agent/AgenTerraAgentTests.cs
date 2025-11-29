using AgenTerra.Core.Agent;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Tests.Agent;

public class AgenTerraAgentTests
{
    [Fact]
    public void Constructor_WithNullChatClient_ThrowsArgumentNullException()
    {
        // Arrange
        var options = new AgenTerraAgentOptions();
        var tools = Array.Empty<AIFunction>();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new AgenTerraAgent(null!, options, tools));
    }

    [Fact]
    public void Constructor_WithNullOptions_ThrowsArgumentNullException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var tools = Array.Empty<AIFunction>();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new AgenTerraAgent(chatClient, null!, tools));
    }

    [Fact]
    public void Constructor_WithNullTools_DoesNotThrow()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();

        // Act
        var agent = new AgenTerraAgent(chatClient, options, null!);

        // Assert
        Assert.NotNull(agent);
        Assert.Empty(agent.Tools);
    }

    [Fact]
    public void Name_ReturnsOptionsName()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions { Name = "Test Agent" };
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act & Assert
        Assert.Equal("Test Agent", agent.Name);
    }

    [Fact]
    public void SessionId_WhenSet_ReturnsConfiguredValue()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions { SessionId = "my-session" };
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act & Assert
        Assert.Equal("my-session", agent.SessionId);
    }

    [Fact]
    public void SessionId_WhenNotSet_ReturnsDefault()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act & Assert
        Assert.Equal("default", agent.SessionId);
    }

    [Fact]
    public void Tools_ReturnsConfiguredTools()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var tools = new[]
        {
            AIFunctionFactory.Create(() => "result1", "tool1", "Tool 1"),
            AIFunctionFactory.Create(() => "result2", "tool2", "Tool 2")
        };
        var agent = new AgenTerraAgent(chatClient, options, tools);

        // Act & Assert
        Assert.Equal(2, agent.Tools.Count);
        Assert.Contains(agent.Tools, t => t.Name == "tool1");
        Assert.Contains(agent.Tools, t => t.Name == "tool2");
    }

    [Fact]
    public async Task ChatAsync_WithEmptyMessage_ThrowsArgumentException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => agent.ChatAsync(""));
    }

    [Fact]
    public async Task ChatAsync_WithWhitespaceMessage_ThrowsArgumentException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => agent.ChatAsync("   "));
    }

    [Fact]
    public async Task ChatAsync_WithValidMessage_ReturnsResponse()
    {
        // Arrange
        var chatClient = new MockChatClient("Hello, user!");
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act
        var response = await agent.ChatAsync("Hello");

        // Assert
        Assert.Equal("Hello, user!", response);
    }

    [Fact]
    public async Task ChatAsync_AddsUserMessageToHistory()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act
        await agent.ChatAsync("Test message");
        var history = agent.GetConversationHistory();

        // Assert
        Assert.Contains(history, m => m.Role == ChatRole.User && m.Text == "Test message");
    }

    [Fact]
    public async Task ChatAsync_AddsAssistantResponseToHistory()
    {
        // Arrange
        var chatClient = new MockChatClient("Response text");
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act
        await agent.ChatAsync("Test message");
        var history = agent.GetConversationHistory();

        // Assert
        Assert.Contains(history, m => m.Role == ChatRole.Assistant);
    }

    [Fact]
    public void GetConversationHistory_WithSystemInstructions_IncludesSystemMessage()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions { SystemInstructions = "You are a helpful assistant." };
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act
        var history = agent.GetConversationHistory();

        // Assert
        Assert.Single(history);
        Assert.Equal(ChatRole.System, history[0].Role);
        Assert.Equal("You are a helpful assistant.", history[0].Text);
    }

    [Fact]
    public void GetConversationHistory_WithoutSystemInstructions_StartsEmpty()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act
        var history = agent.GetConversationHistory();

        // Assert
        Assert.Empty(history);
    }

    [Fact]
    public async Task ClearHistory_RemovesAllExceptSystemMessage()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions { SystemInstructions = "System message" };
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());
        
        await agent.ChatAsync("User message 1");
        await agent.ChatAsync("User message 2");

        // Act
        agent.ClearHistory();
        var history = agent.GetConversationHistory();

        // Assert
        Assert.Single(history);
        Assert.Equal(ChatRole.System, history[0].Role);
    }

    [Fact]
    public async Task ClearHistory_WithoutSystemMessage_ClearsAll()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());
        
        await agent.ChatAsync("User message");

        // Act
        agent.ClearHistory();
        var history = agent.GetConversationHistory();

        // Assert
        Assert.Empty(history);
    }

    [Fact]
    public async Task ChatAsync_WithCancellationToken_SupportsCancellation()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            async () => await agent.ChatAsync("Test", cts.Token));
    }

    [Fact]
    public async Task ChatAsync_WithToolCall_ExecutesTool()
    {
        // Arrange
        var toolExecuted = false;
        var tool = AIFunctionFactory.Create(() =>
        {
            toolExecuted = true;
            return "Tool executed";
        }, "test_tool", "A test tool");

        var chatClient = new MockChatClientWithToolCall("test_tool");
        var options = new AgenTerraAgentOptions();
        var agent = new AgenTerraAgent(chatClient, options, new[] { tool });

        // Act
        await agent.ChatAsync("Use the tool");

        // Assert
        Assert.True(toolExecuted);
    }

    [Fact]
    public void GetConversationHistory_ReturnsNewListInstance()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var options = new AgenTerraAgentOptions { SystemInstructions = "System" };
        var agent = new AgenTerraAgent(chatClient, options, Array.Empty<AIFunction>());

        // Act
        var history1 = agent.GetConversationHistory();
        var history2 = agent.GetConversationHistory();

        // Assert
        Assert.NotSame(history1, history2);
    }

    /// <summary>
    /// A simple mock implementation of IChatClient for testing.
    /// </summary>
    private class MockChatClient : IChatClient
    {
        private readonly string _response;

        public MockChatClient(string response = "Mock response")
        {
            _response = response;
        }

        public ChatClientMetadata Metadata => new("MockProvider", null, "mock-model");

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, _response)));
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

    /// <summary>
    /// Mock chat client that simulates a tool call followed by a final response.
    /// </summary>
    private class MockChatClientWithToolCall : IChatClient
    {
        private readonly string _toolName;
        private bool _toolCallReturned;

        public MockChatClientWithToolCall(string toolName)
        {
            _toolName = toolName;
        }

        public ChatClientMetadata Metadata => new("MockProvider", null, "mock-model");

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            if (!_toolCallReturned)
            {
                _toolCallReturned = true;
                var toolCallContent = new FunctionCallContent("call-1", _toolName, new Dictionary<string, object?>());
                var message = new ChatMessage(ChatRole.Assistant, new AIContent[] { toolCallContent });
                return Task.FromResult(new ChatResponse(message));
            }
            else
            {
                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, "Final response")));
            }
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
