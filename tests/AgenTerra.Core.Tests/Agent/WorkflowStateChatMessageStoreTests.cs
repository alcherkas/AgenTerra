using AgenTerra.Core.Agent;
using AgenTerra.Core.State;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Tests.Agent;

public class WorkflowStateChatMessageStoreTests
{
    [Fact]
    public async Task AddMessagesAsync_PersistsToStateStore()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var sessionId = "test-session";
        var store = new WorkflowStateChatMessageStore(stateStore, sessionId);
        var messages = new[]
        {
            new ChatMessage(ChatRole.User, "Hello"),
            new ChatMessage(ChatRole.Assistant, "Hi there!")
        };

        // Act
        await store.AddMessagesAsync(messages);

        // Assert
        var retrieved = await store.GetMessagesAsync();
        Assert.Equal(2, retrieved.Count());
    }

    [Fact]
    public async Task GetMessagesAsync_ReturnsPersistedMessages()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var sessionId = "test-session";
        var store = new WorkflowStateChatMessageStore(stateStore, sessionId);
        var messages = new[]
        {
            new ChatMessage(ChatRole.User, "Test message"),
            new ChatMessage(ChatRole.Assistant, "Test response")
        };
        await store.AddMessagesAsync(messages);

        // Act
        var retrieved = await store.GetMessagesAsync();
        var messageList = retrieved.ToList();

        // Assert
        Assert.Equal(2, messageList.Count);
        Assert.Equal("user", messageList[0].Role.Value);
        Assert.Equal("Test message", messageList[0].Text);
        Assert.Equal("assistant", messageList[1].Role.Value);
        Assert.Equal("Test response", messageList[1].Text);
    }

    [Fact]
    public async Task ClearAsync_RemovesAllMessages()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var sessionId = "test-session";
        var store = new WorkflowStateChatMessageStore(stateStore, sessionId);
        await store.AddMessagesAsync(new[]
        {
            new ChatMessage(ChatRole.User, "Hello"),
            new ChatMessage(ChatRole.Assistant, "Hi!")
        });

        // Act
        await store.ClearAsync();
        var retrieved = await store.GetMessagesAsync();

        // Assert
        Assert.Empty(retrieved);
    }

    [Fact]
    public async Task LoadsExistingMessages_OnFirstAccess()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var sessionId = "test-session";
        
        // First store - add messages
        var store1 = new WorkflowStateChatMessageStore(stateStore, sessionId);
        await store1.AddMessagesAsync(new[]
        {
            new ChatMessage(ChatRole.User, "Persisted message")
        });

        // Second store - should load existing messages
        var store2 = new WorkflowStateChatMessageStore(stateStore, sessionId);

        // Act
        var retrieved = await store2.GetMessagesAsync();

        // Assert
        Assert.Single(retrieved);
        Assert.Equal("Persisted message", retrieved.First().Text);
    }

    [Fact]
    public async Task AddMessagesAsync_AppendsToExistingMessages()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var sessionId = "test-session";
        var store = new WorkflowStateChatMessageStore(stateStore, sessionId);
        
        await store.AddMessagesAsync(new[] { new ChatMessage(ChatRole.User, "First") });
        await store.AddMessagesAsync(new[] { new ChatMessage(ChatRole.Assistant, "Second") });

        // Act
        var retrieved = await store.GetMessagesAsync();
        var messageList = retrieved.ToList();

        // Assert
        Assert.Equal(2, messageList.Count);
        Assert.Equal("First", messageList[0].Text);
        Assert.Equal("Second", messageList[1].Text);
    }

    [Fact]
    public async Task GetMessagesAsync_ReturnsEmptyForNewSession()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var store = new WorkflowStateChatMessageStore(stateStore, "new-session");

        // Act
        var messages = await store.GetMessagesAsync();

        // Assert
        Assert.Empty(messages);
    }

    [Fact]
    public void Constructor_WithNullStateStore_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => 
            new WorkflowStateChatMessageStore(null!, "session-id"));
    }

    [Fact]
    public void Constructor_WithNullSessionId_ThrowsArgumentNullException()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => 
            new WorkflowStateChatMessageStore(stateStore, null!));
    }

    [Fact]
    public async Task DifferentSessions_HaveIsolatedMessages()
    {
        // Arrange
        using var stateStore = new InMemoryWorkflowStateStore();
        var store1 = new WorkflowStateChatMessageStore(stateStore, "session-1");
        var store2 = new WorkflowStateChatMessageStore(stateStore, "session-2");

        await store1.AddMessagesAsync(new[] { new ChatMessage(ChatRole.User, "Session 1 message") });
        await store2.AddMessagesAsync(new[] { new ChatMessage(ChatRole.User, "Session 2 message") });

        // Act
        var messages1 = await store1.GetMessagesAsync();
        var messages2 = await store2.GetMessagesAsync();

        // Assert
        Assert.Single(messages1);
        Assert.Equal("Session 1 message", messages1.First().Text);
        Assert.Single(messages2);
        Assert.Equal("Session 2 message", messages2.First().Text);
    }
}
