using Microsoft.Extensions.AI;

namespace AgenTerra.Core.Agent;

/// <summary>
/// An AI agent that integrates AgenTerra's reasoning and knowledge capabilities.
/// </summary>
public class AgenTerraAgent
{
    private readonly IChatClient _chatClient;
    private readonly AgenTerraAgentOptions _options;
    private readonly IReadOnlyList<AIFunction> _tools;
    private readonly List<ChatMessage> _conversationHistory;

    /// <summary>
    /// Initializes a new instance of the <see cref="AgenTerraAgent"/> class.
    /// </summary>
    /// <param name="chatClient">The chat client for LLM communication.</param>
    /// <param name="options">The agent configuration options.</param>
    /// <param name="tools">The tools available to the agent.</param>
    public AgenTerraAgent(
        IChatClient chatClient,
        AgenTerraAgentOptions options,
        IEnumerable<AIFunction> tools)
    {
        _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _tools = tools?.ToList() ?? new List<AIFunction>();
        _conversationHistory = new List<ChatMessage>();

        if (!string.IsNullOrWhiteSpace(options.SystemInstructions))
        {
            _conversationHistory.Add(new ChatMessage(ChatRole.System, options.SystemInstructions));
        }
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
    public IReadOnlyList<AIFunction> Tools => _tools;

    /// <summary>
    /// Sends a message to the agent and gets a response.
    /// Automatically handles tool calls in a loop until the agent provides a final response.
    /// </summary>
    /// <param name="message">The user message to send.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The agent's final response.</returns>
    public async Task<string> ChatAsync(string message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message cannot be empty.", nameof(message));
        }

        _conversationHistory.Add(new ChatMessage(ChatRole.User, message));

        var chatOptions = new ChatOptions
        {
            Tools = _tools.Cast<AITool>().ToList()
        };

        // Maximum iterations to prevent infinite loops
        const int maxIterations = 50;
        var iterations = 0;

        while (iterations++ < maxIterations)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var response = await _chatClient.GetResponseAsync(
                _conversationHistory,
                chatOptions,
                cancellationToken);

            _conversationHistory.AddRange(response.Messages);

            // Check if there are tool calls to process
            var toolCalls = response.Messages
                .SelectMany(m => m.Contents)
                .OfType<FunctionCallContent>()
                .ToList();

            if (toolCalls.Count == 0)
            {
                // No tool calls - return the text response
                return response.Text ?? string.Empty;
            }

            // Process tool calls
            var toolResultMessages = new List<ChatMessage>();
            foreach (var toolCall in toolCalls)
            {
                var tool = _tools.FirstOrDefault(t => t.Name == toolCall.Name);
                if (tool != null)
                {
                    try
                    {
                        // Convert arguments to AIFunctionArguments
                        var args = toolCall.Arguments != null 
                            ? new AIFunctionArguments(toolCall.Arguments!) 
                            : new AIFunctionArguments();
                        var result = await tool.InvokeAsync(args, cancellationToken);
                        var resultContent = new FunctionResultContent(toolCall.CallId, result?.ToString() ?? "");
                        toolResultMessages.Add(new ChatMessage(ChatRole.Tool, [resultContent]));
                    }
                    catch (Exception ex)
                    {
                        var errorContent = new FunctionResultContent(toolCall.CallId, $"Error: {ex.Message}");
                        toolResultMessages.Add(new ChatMessage(ChatRole.Tool, [errorContent]));
                    }
                }
                else
                {
                    var errorContent = new FunctionResultContent(toolCall.CallId, $"Error: Unknown tool '{toolCall.Name}'");
                    toolResultMessages.Add(new ChatMessage(ChatRole.Tool, [errorContent]));
                }
            }

            _conversationHistory.AddRange(toolResultMessages);
        }

        // If we hit the iteration limit, return what we have
        return "Agent reached maximum tool call iterations. Please try simplifying your request.";
    }

    /// <summary>
    /// Clears the conversation history (except system message).
    /// </summary>
    public void ClearHistory()
    {
        var systemMessage = _conversationHistory.FirstOrDefault(m => m.Role == ChatRole.System);
        _conversationHistory.Clear();
        if (systemMessage != null)
        {
            _conversationHistory.Add(systemMessage);
        }
    }

    /// <summary>
    /// Gets a copy of the current conversation history.
    /// </summary>
    /// <returns>A read-only list of chat messages in the conversation.</returns>
    public IReadOnlyList<ChatMessage> GetConversationHistory()
    {
        return _conversationHistory.ToList();
    }
}
