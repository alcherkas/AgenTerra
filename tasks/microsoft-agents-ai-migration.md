# Microsoft.Agents.AI Migration

**Priority:** High  
**Status:** Completed  
**Created:** 2025-11-29  
**Completed:** 2025-05-30  
**Estimated Effort:** 2 days  
**Branch:** `feature/microsoft-agents-ai-migration`

## Overview

Migrate AgenTerra's agent implementation from custom `IChatClient`-based tool loop to **Microsoft.Agents.AI** package, leveraging `ChatClientAgent` for built-in tool handling, `AgentThread` for conversation state, and streaming support. This refactors `AgenTerraAgent` as a facade over framework classes while preserving the existing API.

## Goals

1. **Use Microsoft.Agents.AI** - Replace custom tool loop with `ChatClientAgent`
2. **Enable thread persistence** - Implement `WorkflowStateChatMessageStore` backed by `IWorkflowStateStore`
3. **Add streaming support** - Expose `ChatStreamAsync()` returning `IAsyncEnumerable<AgentRunResponseUpdate>`
4. **Preserve existing API** - Keep `ChatAsync()`, `ClearHistory()`, `SessionId`, `Name` unchanged
5. **Minimize custom code** - Reuse framework classes, wrap only where needed

## Supersedes

This task supersedes [mvp-agent-integration.md](mvp-agent-integration.md) which used a custom tool-call loop implementation.

---

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     User Application                         │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    AgenTerraAgent (Facade)                   │
│  ┌─────────────────────────────────────────────────────────┐│
│  │  ChatClientAgent (from Microsoft.Agents.AI)             ││
│  │   • Built-in tool call loop                             ││
│  │   • RunAsync() / RunStreamingAsync()                    ││
│  └─────────────────────────────────────────────────────────┘│
│  ┌─────────────────────────────────────────────────────────┐│
│  │  AgentThread                                            ││
│  │   • Conversation state management                       ││
│  │   • WorkflowStateChatMessageStore for persistence       ││
│  └─────────────────────────────────────────────────────────┘│
│  ┌─────────────────────────────────────────────────────────┐│
│  │  Tools (AIFunction instances):                          ││
│  │   • think      - Step-by-step reasoning                 ││
│  │   • analyze    - Result analysis with next action       ││
│  │   • read_document - Extract text from documents         ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│              WorkflowStateChatMessageStore                   │
│  ┌─────────────────────────────────────────────────────────┐│
│  │  Extends ChatMessageStore                               ││
│  │   • AddMessagesAsync() → serialize to IWorkflowStateStore││
│  │   • ListMessagesAsync() → deserialize from store        ││
│  │   • Key: "agent:messages:{sessionId}"                   ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                  IWorkflowStateStore                         │
│  (InMemoryWorkflowStateStore / future DB implementations)   │
└─────────────────────────────────────────────────────────────┘
```

---

## Dependencies

### Required NuGet Packages

Update `src/AgenTerra.Core/AgenTerra.Core.csproj`:

```xml
<!-- Replace Microsoft.Extensions.AI.Abstractions with full Agent Framework -->
<PackageReference Include="Microsoft.Agents.AI" Version="1.0.0-preview.251125.1" />
```

**Note:** `Microsoft.Agents.AI` includes `Microsoft.Extensions.AI.Abstractions` as a dependency, so all existing types (`IChatClient`, `AIFunction`, `ChatMessage`, etc.) remain available.

---

## Implementation Tasks

### Phase 1: Package Update & Message Store

#### Task 1.1: Update NuGet Package
**File:** `src/AgenTerra.Core/AgenTerra.Core.csproj`

Replace `Microsoft.Extensions.AI.Abstractions` with `Microsoft.Agents.AI`:

```xml
<PackageReference Include="Microsoft.Agents.AI" Version="1.0.0-preview.251125.1" />
```

#### Task 1.2: Create WorkflowStateChatMessageStore
**File:** `src/AgenTerra.Core/Agent/WorkflowStateChatMessageStore.cs`

Implement `ChatMessageStore` that persists to `IWorkflowStateStore`:

```csharp
using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using AgenTerra.Core.State;

namespace AgenTerra.Core.Agent;

/// <summary>
/// A ChatMessageStore implementation that persists messages to IWorkflowStateStore.
/// </summary>
public class WorkflowStateChatMessageStore : ChatMessageStore
{
    private readonly IWorkflowStateStore _stateStore;
    private readonly string _sessionId;
    private readonly JsonSerializerOptions _jsonOptions;
    private List<ChatMessage>? _cachedMessages;

    private string StateKey => $"agent:messages:{_sessionId}";

    /// <summary>
    /// Initializes a new instance of the WorkflowStateChatMessageStore.
    /// </summary>
    /// <param name="stateStore">The workflow state store for persistence.</param>
    /// <param name="sessionId">The session ID to use as the storage key.</param>
    public WorkflowStateChatMessageStore(IWorkflowStateStore stateStore, string sessionId)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        _sessionId = sessionId ?? throw new ArgumentNullException(nameof(sessionId));
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    /// <inheritdoc/>
    public override async Task AddMessagesAsync(
        IEnumerable<ChatMessage> messages,
        CancellationToken cancellationToken = default)
    {
        var existingMessages = await LoadMessagesAsync(cancellationToken);
        existingMessages.AddRange(messages);
        await SaveMessagesAsync(existingMessages, cancellationToken);
        _cachedMessages = existingMessages;
    }

    /// <inheritdoc/>
    public override async Task<IList<ChatMessage>> ListMessagesAsync(
        CancellationToken cancellationToken = default)
    {
        if (_cachedMessages != null)
        {
            return _cachedMessages;
        }

        _cachedMessages = await LoadMessagesAsync(cancellationToken);
        return _cachedMessages;
    }

    /// <summary>
    /// Clears all messages from the store.
    /// </summary>
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _stateStore.DeleteStateAsync(_sessionId, StateKey, cancellationToken);
        _cachedMessages = new List<ChatMessage>();
    }

    private async Task<List<ChatMessage>> LoadMessagesAsync(CancellationToken cancellationToken)
    {
        var json = await _stateStore.GetStateAsync<string>(_sessionId, StateKey, cancellationToken);
        if (string.IsNullOrEmpty(json))
        {
            return new List<ChatMessage>();
        }

        try
        {
            var messages = JsonSerializer.Deserialize<List<SerializedChatMessage>>(json, _jsonOptions);
            return messages?.Select(m => m.ToChatMessage()).ToList() ?? new List<ChatMessage>();
        }
        catch (JsonException)
        {
            return new List<ChatMessage>();
        }
    }

    private async Task SaveMessagesAsync(List<ChatMessage> messages, CancellationToken cancellationToken)
    {
        var serialized = messages.Select(m => SerializedChatMessage.FromChatMessage(m)).ToList();
        var json = JsonSerializer.Serialize(serialized, _jsonOptions);
        await _stateStore.SetStateAsync(_sessionId, StateKey, json, cancellationToken);
    }

    /// <summary>
    /// Simplified message format for JSON serialization.
    /// </summary>
    private class SerializedChatMessage
    {
        public string Role { get; set; } = string.Empty;
        public string? Text { get; set; }

        public static SerializedChatMessage FromChatMessage(ChatMessage message)
        {
            return new SerializedChatMessage
            {
                Role = message.Role.Value,
                Text = message.Text
            };
        }

        public ChatMessage ToChatMessage()
        {
            var role = Role switch
            {
                "system" => ChatRole.System,
                "user" => ChatRole.User,
                "assistant" => ChatRole.Assistant,
                "tool" => ChatRole.Tool,
                _ => new ChatRole(Role)
            };
            return new ChatMessage(role, Text ?? string.Empty);
        }
    }
}
```

---

### Phase 2: Agent Refactoring

#### Task 2.1: Refactor AgenTerraAgent
**File:** `src/AgenTerra.Core/Agent/AgenTerraAgent.cs`

Replace custom tool loop with `ChatClientAgent` delegation:

```csharp
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent;

/// <summary>
/// An AI agent that integrates AgenTerra's reasoning and knowledge capabilities.
/// This is a facade over ChatClientAgent from Microsoft.Agents.AI.
/// </summary>
public class AgenTerraAgent
{
    private readonly ChatClientAgent _agent;
    private readonly AgentThread _thread;
    private readonly AgenTerraAgentOptions _options;
    private readonly WorkflowStateChatMessageStore? _messageStore;

    /// <summary>
    /// Initializes a new instance of the AgenTerraAgent class.
    /// </summary>
    /// <param name="agent">The underlying ChatClientAgent.</param>
    /// <param name="thread">The agent thread for conversation state.</param>
    /// <param name="options">The agent configuration options.</param>
    /// <param name="messageStore">Optional message store for persistence.</param>
    internal AgenTerraAgent(
        ChatClientAgent agent,
        AgentThread thread,
        AgenTerraAgentOptions options,
        WorkflowStateChatMessageStore? messageStore = null)
    {
        _agent = agent ?? throw new ArgumentNullException(nameof(agent));
        _thread = thread ?? throw new ArgumentNullException(nameof(thread));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _messageStore = messageStore;
    }

    /// <summary>
    /// Gets the session ID for this agent instance.
    /// </summary>
    public string SessionId => _options.SessionId ?? "default";

    /// <summary>
    /// Gets the agent name.
    /// </summary>
    public string Name => _options.Name;

    /// <summary>
    /// Gets the available tools for this agent.
    /// </summary>
    public IReadOnlyList<AIFunction> Tools => _options.Tools;

    /// <summary>
    /// Gets the underlying AgentThread for advanced scenarios.
    /// </summary>
    public AgentThread Thread => _thread;

    /// <summary>
    /// Sends a message to the agent and gets a response.
    /// The ChatClientAgent handles tool calls automatically.
    /// </summary>
    /// <param name="message">The user message to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent's final response text.</returns>
    public async Task<string> ChatAsync(string message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message cannot be empty.", nameof(message));
        }

        var response = await _agent.RunAsync(message, _thread, cancellationToken: cancellationToken);
        return response.Text ?? string.Empty;
    }

    /// <summary>
    /// Sends a message to the agent and streams the response.
    /// </summary>
    /// <param name="message">The user message to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>An async enumerable of response updates.</returns>
    public async IAsyncEnumerable<AgentRunResponseUpdate> ChatStreamAsync(
        string message,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message cannot be empty.", nameof(message));
        }

        await foreach (var update in _agent.RunStreamingAsync(message, _thread, cancellationToken: cancellationToken))
        {
            yield return update;
        }
    }

    /// <summary>
    /// Clears the conversation history.
    /// </summary>
    public async Task ClearHistoryAsync(CancellationToken cancellationToken = default)
    {
        if (_messageStore != null)
        {
            await _messageStore.ClearAsync(cancellationToken);
        }
    }

    /// <summary>
    /// Gets a copy of the current conversation history.
    /// </summary>
    /// <returns>A read-only list of chat messages in the conversation.</returns>
    public async Task<IReadOnlyList<ChatMessage>> GetConversationHistoryAsync(
        CancellationToken cancellationToken = default)
    {
        if (_messageStore != null)
        {
            var messages = await _messageStore.ListMessagesAsync(cancellationToken);
            return messages.ToList();
        }
        return Array.Empty<ChatMessage>();
    }
}
```

#### Task 2.2: Update AgenTerraAgentOptions
**File:** `src/AgenTerra.Core/Agent/AgenTerraAgentOptions.cs`

Add Tools property for internal use:

```csharp
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent;

/// <summary>
/// Configuration options for AgenTerraAgent.
/// </summary>
public class AgenTerraAgentOptions
{
    /// <summary>
    /// Gets or sets the agent name.
    /// </summary>
    public string Name { get; set; } = "AgenTerra Assistant";

    /// <summary>
    /// Gets or sets the system instructions for the agent.
    /// </summary>
    public string? SystemInstructions { get; set; }

    /// <summary>
    /// Gets or sets whether to enable reasoning tools (think/analyze).
    /// </summary>
    public bool EnableReasoningTools { get; set; } = true;

    /// <summary>
    /// Gets or sets whether to enable knowledge/document tools.
    /// </summary>
    public bool EnableKnowledgeTools { get; set; } = true;

    /// <summary>
    /// Gets or sets the session ID for state management.
    /// If null, a new session ID will be generated.
    /// </summary>
    public string? SessionId { get; set; }

    /// <summary>
    /// Gets or sets the tools available to the agent.
    /// This is set internally by the builder.
    /// </summary>
    internal IReadOnlyList<AIFunction> Tools { get; set; } = Array.Empty<AIFunction>();

    /// <summary>
    /// Default system instructions that guide the agent to use reasoning tools.
    /// </summary>
    public const string DefaultSystemInstructions = """
        You are an AI assistant with advanced reasoning capabilities.

        When solving complex problems or answering questions that require analysis:

        1. **Think First**: Use the 'think' tool to break down the problem:
           - Identify key components
           - Consider different approaches
           - Plan your steps

        2. **Analyze Progress**: Use the 'analyze' tool after each step:
           - Evaluate what you learned
           - Decide if you need more information
           - Determine the next action (continue, validate, or final_answer)

        3. **Use Knowledge Tools**: When you need information from documents:
           - Use 'read_document' to extract text from files
           - Reference the content in your reasoning

        Always show your work through these tools - it helps ensure accuracy and transparency.
        """;
}
```

---

### Phase 3: Builder Update

#### Task 3.1: Update AgenTerraAgentBuilder
**File:** `src/AgenTerra.Core/Agent/AgenTerraAgentBuilder.cs`

Use `ChatClientAgent` and support `IWorkflowStateStore`:

```csharp
using AgenTerra.Core.Agent.Tools;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent;

/// <summary>
/// Builder for creating configured AgenTerraAgent instances.
/// </summary>
public class AgenTerraAgentBuilder
{
    private IChatClient? _chatClient;
    private IReasoningTool? _reasoningTool;
    private DocumentReaderFactory? _readerFactory;
    private IWorkflowStateStore? _stateStore;
    private readonly AgenTerraAgentOptions _options = new();
    private readonly List<AIFunction> _additionalTools = new();

    /// <summary>
    /// Sets the chat client for the agent.
    /// </summary>
    public AgenTerraAgentBuilder WithChatClient(IChatClient chatClient)
    {
        _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
        return this;
    }

    /// <summary>
    /// Sets the agent name.
    /// </summary>
    public AgenTerraAgentBuilder WithName(string name)
    {
        _options.Name = name ?? throw new ArgumentNullException(nameof(name));
        return this;
    }

    /// <summary>
    /// Sets the system instructions for the agent.
    /// </summary>
    public AgenTerraAgentBuilder WithInstructions(string instructions)
    {
        _options.SystemInstructions = instructions;
        return this;
    }

    /// <summary>
    /// Sets the system instructions to the default reasoning-focused instructions.
    /// </summary>
    public AgenTerraAgentBuilder WithDefaultInstructions()
    {
        _options.SystemInstructions = AgenTerraAgentOptions.DefaultSystemInstructions;
        return this;
    }

    /// <summary>
    /// Sets the session ID for state management.
    /// </summary>
    public AgenTerraAgentBuilder WithSessionId(string sessionId)
    {
        _options.SessionId = sessionId ?? throw new ArgumentNullException(nameof(sessionId));
        return this;
    }

    /// <summary>
    /// Enables reasoning tools (think/analyze) with the specified reasoning tool instance.
    /// </summary>
    public AgenTerraAgentBuilder WithReasoningTools(IReasoningTool reasoningTool)
    {
        _reasoningTool = reasoningTool ?? throw new ArgumentNullException(nameof(reasoningTool));
        _options.EnableReasoningTools = true;
        return this;
    }

    /// <summary>
    /// Enables knowledge/document tools with the specified reader factory.
    /// </summary>
    public AgenTerraAgentBuilder WithKnowledgeTools(DocumentReaderFactory readerFactory)
    {
        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
        _options.EnableKnowledgeTools = true;
        return this;
    }

    /// <summary>
    /// Sets the workflow state store for conversation persistence.
    /// </summary>
    public AgenTerraAgentBuilder WithStateStore(IWorkflowStateStore stateStore)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        return this;
    }

    /// <summary>
    /// Adds a custom AIFunction tool to the agent.
    /// </summary>
    public AgenTerraAgentBuilder WithTool(AIFunction tool)
    {
        _additionalTools.Add(tool ?? throw new ArgumentNullException(nameof(tool)));
        return this;
    }

    /// <summary>
    /// Adds multiple custom AIFunction tools to the agent.
    /// </summary>
    public AgenTerraAgentBuilder WithTools(IEnumerable<AIFunction> tools)
    {
        if (tools == null) throw new ArgumentNullException(nameof(tools));
        _additionalTools.AddRange(tools);
        return this;
    }

    /// <summary>
    /// Builds the configured AgenTerraAgent.
    /// </summary>
    public AgenTerraAgent Build()
    {
        if (_chatClient == null)
        {
            throw new InvalidOperationException("ChatClient is required. Call WithChatClient() before Build().");
        }

        var sessionId = _options.SessionId ?? Guid.NewGuid().ToString();
        _options.SessionId = sessionId;

        // Collect all tools
        var tools = new List<AIFunction>();

        if (_options.EnableReasoningTools && _reasoningTool != null)
        {
            var reasoningFunctions = new ReasoningToolFunctions(_reasoningTool, sessionId);
            tools.AddRange(reasoningFunctions.GetFunctions());
        }

        if (_options.EnableKnowledgeTools && _readerFactory != null)
        {
            var knowledgeFunctions = new KnowledgeToolFunctions(_readerFactory);
            tools.AddRange(knowledgeFunctions.GetFunctions());
        }

        tools.AddRange(_additionalTools);
        _options.Tools = tools;

        // Create ChatClientAgent using extension method
        var agent = _chatClient.CreateAIAgent(
            instructions: _options.SystemInstructions,
            name: _options.Name,
            tools: tools.Cast<AITool>().ToList());

        // Create thread with or without persistence
        AgentThread thread;
        WorkflowStateChatMessageStore? messageStore = null;

        if (_stateStore != null)
        {
            messageStore = new WorkflowStateChatMessageStore(_stateStore, sessionId);
            thread = agent.GetNewThread(messageStore);
        }
        else
        {
            thread = agent.GetNewThread();
        }

        return new AgenTerraAgent(agent, thread, _options, messageStore);
    }
}
```

---

### Phase 4: DI & Samples

#### Task 4.1: Update ServiceCollectionExtensions
**File:** `src/AgenTerra.Core/ServiceCollectionExtensions.cs`

Auto-inject `IWorkflowStateStore` when available:

```csharp
/// <summary>
/// Adds AgenTerra agent services with a configured chat client.
/// </summary>
public static IServiceCollection AddAgenTerraAgent(
    this IServiceCollection services,
    Func<IServiceProvider, IChatClient> chatClientFactory,
    Action<AgenTerraAgentOptions>? configureOptions = null)
{
    // Ensure core services are registered
    services.AddAgenTerra();

    // Register agent as transient (each request gets fresh conversation)
    services.AddTransient(sp =>
    {
        var options = new AgenTerraAgentOptions();
        configureOptions?.Invoke(options);

        var builder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClientFactory(sp))
            .WithName(options.Name)
            .WithReasoningTools(sp.GetRequiredService<IReasoningTool>())
            .WithKnowledgeTools(sp.GetRequiredService<DocumentReaderFactory>());

        // Auto-inject state store if registered
        var stateStore = sp.GetService<IWorkflowStateStore>();
        if (stateStore != null)
        {
            builder.WithStateStore(stateStore);
        }

        if (!string.IsNullOrWhiteSpace(options.SystemInstructions))
        {
            builder.WithInstructions(options.SystemInstructions);
        }

        if (!string.IsNullOrWhiteSpace(options.SessionId))
        {
            builder.WithSessionId(options.SessionId);
        }

        return builder.Build();
    });

    return services;
}
```

#### Task 4.2: Update AgentIntegrationSample
**File:** `samples/AgenTerra.Sample/AgentIntegrationSample.cs`

Add streaming demonstration:

```csharp
// Add streaming example after the ChatAsync call:

Console.WriteLine("=== Streaming Example ===");
Console.WriteLine("User: What is 2 + 2?");
Console.Write("Agent: ");

await foreach (var update in agent.ChatStreamAsync("What is 2 + 2?"))
{
    if (update.Text != null)
    {
        Console.Write(update.Text);
    }
}
Console.WriteLine();
```

---

## Success Criteria

- [x] Package updated from `Microsoft.Extensions.AI.Abstractions` to `Microsoft.Agents.AI`
- [x] `WorkflowStateChatMessageStore` persists messages via `IWorkflowStateStore`
- [x] `AgenTerraAgent` delegates to `ChatClientAgent` (no custom tool loop)
- [x] `ChatAsync(string)` returns final response text (unchanged API)
- [x] `ChatStreamAsync(string)` returns `IAsyncEnumerable<AgentRunResponseUpdate>`
- [x] `ClearHistoryAsync()` clears the message store
- [x] `GetThread()` exposes underlying `AgentThread` for advanced use
- [x] Messages persist across agent rebuilds with same SessionId
- [x] Builder supports `WithStateStore(IWorkflowStateStore)`
- [x] DI auto-injects `IWorkflowStateStore` when registered
- [x] All existing tests pass
- [x] New tests cover `WorkflowStateChatMessageStore` and streaming

---

## Test Plan

### New Test Files

**File:** `tests/AgenTerra.Core.Tests/Agent/WorkflowStateChatMessageStoreTests.cs`

- `AddMessagesAsync_PersistsToStateStore`
- `ListMessagesAsync_ReturnsPersistedMessages`
- `ClearAsync_RemovesAllMessages`
- `LoadsExistingMessages_OnFirstAccess`

**File:** `tests/AgenTerra.Core.Tests/Agent/AgenTerraAgentTests.cs` (update)

- `ChatAsync_DelegatesToChatClientAgent`
- `ChatStreamAsync_ReturnsUpdates`
- `ClearHistoryAsync_ClearsMessageStore`

**File:** `tests/AgenTerra.Core.Tests/Agent/AgenTerraAgentBuilderTests.cs` (update)

- `Build_WithStateStore_CreatesThreadWithMessageStore`
- `Build_WithoutStateStore_CreatesInMemoryThread`

---

## References

- [Microsoft.Agents.AI NuGet](https://www.nuget.org/packages/Microsoft.Agents.AI)
- [Microsoft Agent Framework GitHub](https://github.com/microsoft/agent-framework)
- [ChatClientAgent Source](https://github.com/microsoft/agent-framework/tree/main/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatClientAgent.cs)
- [ChatMessageStore Source](https://github.com/microsoft/agent-framework/tree/main/dotnet/src/Microsoft.Agents.AI/ChatClient/ChatMessageStore.cs)
- [Superseded: mvp-agent-integration.md](mvp-agent-integration.md)
