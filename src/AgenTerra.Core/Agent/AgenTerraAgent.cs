using System.Runtime.CompilerServices;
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
    /// Initializes a new instance of the <see cref="AgenTerraAgent"/> class.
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
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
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
            var messages = await _messageStore.GetMessagesAsync(cancellationToken);
            return messages.ToList();
        }
        return Array.Empty<ChatMessage>();
    }
}
