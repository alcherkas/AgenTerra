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
    /// <param name="chatClient">The chat client to use for LLM communication.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithChatClient(IChatClient chatClient)
    {
        _chatClient = chatClient ?? throw new ArgumentNullException(nameof(chatClient));
        return this;
    }

    /// <summary>
    /// Sets the agent name.
    /// </summary>
    /// <param name="name">The name for the agent.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithName(string name)
    {
        _options.Name = name ?? throw new ArgumentNullException(nameof(name));
        return this;
    }

    /// <summary>
    /// Sets the system instructions for the agent.
    /// </summary>
    /// <param name="instructions">The system instructions.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithInstructions(string instructions)
    {
        _options.SystemInstructions = instructions;
        return this;
    }

    /// <summary>
    /// Sets the system instructions to the default reasoning-focused instructions.
    /// </summary>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithDefaultInstructions()
    {
        _options.SystemInstructions = AgenTerraAgentOptions.DefaultSystemInstructions;
        return this;
    }

    /// <summary>
    /// Sets the session ID for state management.
    /// </summary>
    /// <param name="sessionId">The session ID to use.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithSessionId(string sessionId)
    {
        _options.SessionId = sessionId ?? throw new ArgumentNullException(nameof(sessionId));
        return this;
    }

    /// <summary>
    /// Enables reasoning tools (think/analyze) with the specified reasoning tool instance.
    /// </summary>
    /// <param name="reasoningTool">The reasoning tool to use.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithReasoningTools(IReasoningTool reasoningTool)
    {
        _reasoningTool = reasoningTool ?? throw new ArgumentNullException(nameof(reasoningTool));
        _options.EnableReasoningTools = true;
        return this;
    }

    /// <summary>
    /// Enables knowledge/document tools with the specified reader factory.
    /// </summary>
    /// <param name="readerFactory">The document reader factory to use.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithKnowledgeTools(DocumentReaderFactory readerFactory)
    {
        _readerFactory = readerFactory ?? throw new ArgumentNullException(nameof(readerFactory));
        _options.EnableKnowledgeTools = true;
        return this;
    }

    /// <summary>
    /// Sets the workflow state store for conversation persistence.
    /// </summary>
    /// <param name="stateStore">The workflow state store to use.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithStateStore(IWorkflowStateStore stateStore)
    {
        _stateStore = stateStore ?? throw new ArgumentNullException(nameof(stateStore));
        return this;
    }

    /// <summary>
    /// Adds a custom AIFunction tool to the agent.
    /// </summary>
    /// <param name="tool">The tool to add.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithTool(AIFunction tool)
    {
        _additionalTools.Add(tool ?? throw new ArgumentNullException(nameof(tool)));
        return this;
    }

    /// <summary>
    /// Adds multiple custom AIFunction tools to the agent.
    /// </summary>
    /// <param name="tools">The tools to add.</param>
    /// <returns>The builder instance for method chaining.</returns>
    public AgenTerraAgentBuilder WithTools(IEnumerable<AIFunction> tools)
    {
        if (tools == null) throw new ArgumentNullException(nameof(tools));
        _additionalTools.AddRange(tools);
        return this;
    }

    /// <summary>
    /// Builds the configured AgenTerraAgent.
    /// </summary>
    /// <returns>A configured AgenTerraAgent instance.</returns>
    /// <exception cref="InvalidOperationException">Thrown when required dependencies are not set.</exception>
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

        // Add reasoning tools
        if (_options.EnableReasoningTools && _reasoningTool != null)
        {
            var reasoningFunctions = new ReasoningToolFunctions(_reasoningTool, sessionId);
            tools.AddRange(reasoningFunctions.GetFunctions());
        }

        // Add knowledge tools
        if (_options.EnableKnowledgeTools && _readerFactory != null)
        {
            var knowledgeFunctions = new KnowledgeToolFunctions(_readerFactory);
            tools.AddRange(knowledgeFunctions.GetFunctions());
        }

        // Add custom tools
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
