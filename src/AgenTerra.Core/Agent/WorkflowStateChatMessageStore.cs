using System.Text.Json;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using AgenTerra.Core.State;

namespace AgenTerra.Core.Agent;

/// <summary>
/// A ChatMessageStore implementation that persists messages to IWorkflowStateStore.
/// Uses System.Text.Json for serialization of chat messages.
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
        ArgumentNullException.ThrowIfNull(messages);
        
        var existingMessages = await LoadMessagesAsync(cancellationToken);
        existingMessages.AddRange(messages);
        await SaveMessagesAsync(existingMessages, cancellationToken);
        _cachedMessages = existingMessages;
    }

    /// <inheritdoc/>
    public override async Task<IEnumerable<ChatMessage>> GetMessagesAsync(
        CancellationToken cancellationToken = default)
    {
        if (_cachedMessages != null)
        {
            return _cachedMessages;
        }

        _cachedMessages = await LoadMessagesAsync(cancellationToken);
        return _cachedMessages;
    }

    /// <inheritdoc/>
    public override JsonElement Serialize(JsonSerializerOptions? jsonSerializerOptions = null)
    {
        var state = new StoreState
        {
            SessionId = _sessionId,
            Messages = _cachedMessages?.Select(m => SerializedChatMessage.FromChatMessage(m)).ToList() 
                       ?? new List<SerializedChatMessage>()
        };

        var jso = jsonSerializerOptions ?? _jsonOptions;
        return JsonSerializer.SerializeToElement(state, jso);
    }

    /// <summary>
    /// Clears all messages from the store.
    /// </summary>
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        // Clear by setting empty list
        await _stateStore.SetStateAsync(_sessionId, StateKey, string.Empty, cancellationToken);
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
    /// State object for serialization.
    /// </summary>
    private sealed class StoreState
    {
        public string SessionId { get; set; } = string.Empty;
        public List<SerializedChatMessage> Messages { get; set; } = new();
    }

    /// <summary>
    /// Simplified message format for JSON serialization.
    /// ChatMessage from Microsoft.Extensions.AI has complex content types that need simplification.
    /// </summary>
    private sealed class SerializedChatMessage
    {
        public string Role { get; set; } = string.Empty;
        public string? Text { get; set; }
        public string? AuthorName { get; set; }

        public static SerializedChatMessage FromChatMessage(ChatMessage message)
        {
            return new SerializedChatMessage
            {
                Role = message.Role.Value,
                Text = message.Text,
                AuthorName = message.AuthorName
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
            
            var message = new ChatMessage(role, Text ?? string.Empty);
            if (!string.IsNullOrEmpty(AuthorName))
            {
                message.AuthorName = AuthorName;
            }
            return message;
        }
    }
}
