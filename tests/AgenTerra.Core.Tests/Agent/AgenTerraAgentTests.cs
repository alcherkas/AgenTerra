using AgenTerra.Core.Agent;
using AgenTerra.Core.State;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Tests.Agent;

public class AgenTerraAgentTests
{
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
        Assert.Equal("AgenTerra Assistant", agent.Name);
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
    public async Task ChatAsync_WithEmptyMessage_ThrowsArgumentException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => agent.ChatAsync(""));
    }

    [Fact]
    public async Task ChatAsync_WithWhitespaceMessage_ThrowsArgumentException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(() => agent.ChatAsync("   "));
    }

    [Fact]
    public async Task ChatAsync_WithValidMessage_ReturnsResponse()
    {
        // Arrange
        var chatClient = new MockChatClient("Hello, user!");
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act
        var response = await agent.ChatAsync("Hello");

        // Assert
        Assert.Equal("Hello, user!", response);
    }

    [Fact]
    public void Tools_ReturnsEmptyWhenNoToolsConfigured()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert
        Assert.Empty(agent.Tools);
    }

    [Fact]
    public void Tools_ReturnsCustomTools()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var customTool = AIFunctionFactory.Create(() => "result", "test_tool", "A test tool");
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithTool(customTool)
            .Build();

        // Act & Assert
        Assert.Single(agent.Tools);
        Assert.Contains(agent.Tools, t => t.Name == "test_tool");
    }

    [Fact]
    public void Thread_ReturnsAgentThread()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert
        Assert.NotNull(agent.Thread);
    }

    [Fact]
    public async Task ChatStreamAsync_WithEmptyMessage_ThrowsArgumentException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await foreach (var _ in agent.ChatStreamAsync(""))
            {
            }
        });
    }

    [Fact]
    public async Task ChatStreamAsync_WithWhitespaceMessage_ThrowsArgumentException()
    {
        // Arrange
        var chatClient = new MockChatClient();
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await foreach (var _ in agent.ChatStreamAsync("   "))
            {
            }
        });
    }

    [Fact]
    public async Task ClearHistoryAsync_WithStateStore_ClearsMessages()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var chatClient = new MockChatClient("Response");
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithStateStore(stateStore)
            .Build();

        // Send a message first
        await agent.ChatAsync("Hello");

        // Act
        await agent.ClearHistoryAsync();

        // Assert - should not throw
        var history = await agent.GetConversationHistoryAsync();
        Assert.Empty(history);
    }

    [Fact]
    public async Task ClearHistoryAsync_WithoutStateStore_DoesNotThrow()
    {
        // Arrange
        var chatClient = new MockChatClient("Response");
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act & Assert - should not throw
        await agent.ClearHistoryAsync();
    }

    [Fact]
    public async Task GetConversationHistoryAsync_WithoutStateStore_ReturnsEmpty()
    {
        // Arrange
        var chatClient = new MockChatClient("Response");
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .Build();

        // Act
        var history = await agent.GetConversationHistoryAsync();

        // Assert
        Assert.Empty(history);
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

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            
            // Create a response update with text content
            var textContent = new TextContent(_response);
            var update = new ChatResponseUpdate
            {
                Role = ChatRole.Assistant,
                Contents = [textContent]
            };
            yield return update;
            await Task.CompletedTask;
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
