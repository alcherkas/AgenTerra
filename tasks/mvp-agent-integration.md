# MVP Agent Integration

> ⚠️ **SUPERSEDED**: This task has been replaced by [microsoft-agents-ai-migration.md](microsoft-agents-ai-migration.md) which uses `Microsoft.Agents.AI` package with `ChatClientAgent` instead of a custom tool loop implementation.

**Priority:** High  
**Status:** Superseded  
**Created:** 2024-11-29  
**Estimated Effort:** 2-3 days

## Overview

Create a minimal viable agent integration that connects AgenTerra's existing features (Reasoning Tools, Workflow State, Knowledge Readers) with Microsoft's AI abstractions, enabling an LLM-powered agent to use these capabilities as tools.

## Goals

1. **Enable AI agents to use AgenTerra features** - Expose existing capabilities as `AIFunction` tools
2. **Provide simple agent creation** - Easy-to-use builder pattern for creating configured agents
3. **Maintain flexibility** - Support any `IChatClient` implementation (OpenAI, Azure, Anthropic, etc.)
4. **Follow existing patterns** - Consistent with current codebase conventions

## Non-Goals (Deferred)

- Streaming response support
- Multi-agent orchestration
- AgentOS/REST API deployment
- Automatic conversation history persistence
- Advanced memory management

---

## Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     User Application                         │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    AgenTerraAgent                            │
│  ┌─────────────────────────────────────────────────────────┐│
│  │  IChatClient (injected - OpenAI, Azure, Anthropic, etc) ││
│  └─────────────────────────────────────────────────────────┘│
│  ┌─────────────────────────────────────────────────────────┐│
│  │  Tools (AIFunction instances):                          ││
│  │   • think      - Step-by-step reasoning                 ││
│  │   • analyze    - Result analysis with next action       ││
│  │   • read_document - Extract text from documents         ││
│  └─────────────────────────────────────────────────────────┘│
│  ┌─────────────────────────────────────────────────────────┐│
│  │  Session State (optional):                              ││
│  │   • IWorkflowStateStore for persistence                 ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
```

---

## Dependencies

### Required NuGet Packages

Add to `src/AgenTerra.Core/AgenTerra.Core.csproj`:

```xml
<!-- Microsoft.Extensions.AI abstractions for AIFunction, IChatClient -->
<PackageReference Include="Microsoft.Extensions.AI.Abstractions" Version="9.0.0-preview.9.24556.5" />
```

### Optional Packages (for samples)

Add to `samples/AgenTerra.Sample/AgenTerra.Sample.csproj`:

```xml
<!-- OpenAI chat client implementation -->
<PackageReference Include="Microsoft.Extensions.AI.OpenAI" Version="9.0.0-preview.9.24556.5" />
<PackageReference Include="OpenAI" Version="2.1.0" />
```

---

## Implementation Tasks

### Phase 1: Core Infrastructure

#### Task 1.1: Add NuGet Dependencies
**Files:** `src/AgenTerra.Core/AgenTerra.Core.csproj`

Add `Microsoft.Extensions.AI.Abstractions` package reference.

#### Task 1.2: Create Agent Options
**File:** `src/AgenTerra.Core/Agent/AgenTerraAgentOptions.cs`

```csharp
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
}
```

---

### Phase 2: Tool Wrappers

#### Task 2.1: Create Reasoning Tools Wrapper
**File:** `src/AgenTerra.Core/Agent/Tools/ReasoningToolFunctions.cs`

Expose `IReasoningTool` methods as `AIFunction` instances:

```csharp
namespace AgenTerra.Core.Agent.Tools;

/// <summary>
/// Provides AIFunction wrappers for reasoning capabilities.
/// </summary>
public class ReasoningToolFunctions
{
    private readonly IReasoningTool _reasoningTool;
    private readonly string _sessionId;
    
    public ReasoningToolFunctions(IReasoningTool reasoningTool, string sessionId)
    {
        _reasoningTool = reasoningTool;
        _sessionId = sessionId;
    }
    
    /// <summary>
    /// Creates AIFunction instances for reasoning tools.
    /// </summary>
    public IEnumerable<AIFunction> GetFunctions()
    {
        yield return AIFunctionFactory.Create(ThinkAsync, "think", 
            "Record a thinking step for step-by-step reasoning. Use this to break down complex problems.");
        yield return AIFunctionFactory.Create(AnalyzeAsync, "analyze",
            "Analyze results and determine next steps. Use after thinking or tool calls.");
    }
    
    [Description("Record a thinking step with your reasoning process")]
    private async Task<string> ThinkAsync(
        [Description("Brief title for this thinking step")] string title,
        [Description("Your detailed thought process")] string thought,
        [Description("Optional: planned action based on this thought")] string? action = null,
        [Description("Confidence level 0.0-1.0")] double confidence = 0.8,
        CancellationToken cancellationToken = default)
    {
        var input = new ThinkInput(_sessionId, title, thought, action, confidence);
        return await _reasoningTool.ThinkAsync(input, cancellationToken);
    }
    
    [Description("Analyze results and decide next action")]
    private async Task<string> AnalyzeAsync(
        [Description("Brief title for this analysis")] string title,
        [Description("The result being analyzed")] string result,
        [Description("Your analysis of the result")] string analysis,
        [Description("Next action: Continue, Validate, or FinalAnswer")] NextAction nextAction = NextAction.Continue,
        [Description("Confidence level 0.0-1.0")] double confidence = 0.8,
        CancellationToken cancellationToken = default)
    {
        var input = new AnalyzeInput(_sessionId, title, result, analysis, nextAction, confidence);
        return await _reasoningTool.AnalyzeAsync(input, cancellationToken);
    }
}
```

#### Task 2.2: Create Knowledge Tools Wrapper
**File:** `src/AgenTerra.Core/Agent/Tools/KnowledgeToolFunctions.cs`

Expose document reading as `AIFunction`:

```csharp
namespace AgenTerra.Core.Agent.Tools;

/// <summary>
/// Provides AIFunction wrappers for knowledge/document reading capabilities.
/// </summary>
public class KnowledgeToolFunctions
{
    private readonly DocumentReaderFactory _readerFactory;
    
    public KnowledgeToolFunctions(DocumentReaderFactory readerFactory)
    {
        _readerFactory = readerFactory;
    }
    
    /// <summary>
    /// Creates AIFunction instances for knowledge tools.
    /// </summary>
    public IEnumerable<AIFunction> GetFunctions()
    {
        yield return AIFunctionFactory.Create(ReadDocumentAsync, "read_document",
            "Read and extract text content from a document file.");
    }
    
    [Description("Read text content from a document file (supports .txt, .md, .pdf)")]
    private async Task<string> ReadDocumentAsync(
        [Description("Full path to the document file")] string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!_readerFactory.IsSupported(filePath))
        {
            var supported = string.Join(", ", _readerFactory.GetSupportedExtensions());
            return $"Error: Unsupported file type. Supported extensions: {supported}";
        }
        
        try
        {
            var content = await _readerFactory.ReadDocumentAsync(filePath, cancellationToken);
            return $"Document: {content.FileName}\n" +
                   $"Characters: {content.CharacterCount}\n" +
                   $"---\n{content.Text}";
        }
        catch (Exception ex)
        {
            return $"Error reading document: {ex.Message}";
        }
    }
}
```

---

### Phase 3: Agent Implementation

#### Task 3.1: Create AgenTerraAgent
**File:** `src/AgenTerra.Core/Agent/AgenTerraAgent.cs`

Main agent class that orchestrates chat with tools:

```csharp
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
    
    public AgenTerraAgent(
        IChatClient chatClient,
        AgenTerraAgentOptions options,
        IEnumerable<AIFunction> tools)
    {
        _chatClient = chatClient;
        _options = options;
        _tools = tools.ToList();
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
    /// Sends a message to the agent and gets a response.
    /// Automatically handles tool calls in a loop until the agent provides a final response.
    /// </summary>
    public async Task<string> ChatAsync(string message, CancellationToken cancellationToken = default)
    {
        _conversationHistory.Add(new ChatMessage(ChatRole.User, message));
        
        var chatOptions = new ChatOptions
        {
            Tools = _tools.Cast<AITool>().ToList()
        };
        
        while (true)
        {
            var response = await _chatClient.GetResponseAsync(
                _conversationHistory, 
                chatOptions, 
                cancellationToken);
            
            _conversationHistory.Add(response.Message);
            
            // Check if there are tool calls to process
            var toolCalls = response.Message.Contents
                .OfType<FunctionCallContent>()
                .ToList();
            
            if (toolCalls.Count == 0)
            {
                // No tool calls - return the text response
                return response.Message.Text ?? string.Empty;
            }
            
            // Process tool calls
            foreach (var toolCall in toolCalls)
            {
                var tool = _tools.FirstOrDefault(t => t.Name == toolCall.Name);
                if (tool != null)
                {
                    var result = await tool.InvokeAsync(toolCall.Arguments, cancellationToken);
                    var resultContent = new FunctionResultContent(toolCall.CallId, result?.ToString() ?? "");
                    _conversationHistory.Add(new ChatMessage(ChatRole.Tool, [resultContent]));
                }
            }
        }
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
}
```

#### Task 3.2: Create Agent Builder
**File:** `src/AgenTerra.Core/Agent/AgenTerraAgentBuilder.cs`

Fluent builder for easy agent creation:

```csharp
namespace AgenTerra.Core.Agent;

/// <summary>
/// Builder for creating configured AgenTerraAgent instances.
/// </summary>
public class AgenTerraAgentBuilder
{
    private IChatClient? _chatClient;
    private IReasoningTool? _reasoningTool;
    private DocumentReaderFactory? _readerFactory;
    private readonly AgenTerraAgentOptions _options = new();
    private readonly List<AIFunction> _additionalTools = new();
    
    /// <summary>
    /// Sets the chat client for the agent.
    /// </summary>
    public AgenTerraAgentBuilder WithChatClient(IChatClient chatClient)
    {
        _chatClient = chatClient;
        return this;
    }
    
    /// <summary>
    /// Sets the agent name.
    /// </summary>
    public AgenTerraAgentBuilder WithName(string name)
    {
        _options.Name = name;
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
    /// Sets the session ID for state management.
    /// </summary>
    public AgenTerraAgentBuilder WithSessionId(string sessionId)
    {
        _options.SessionId = sessionId;
        return this;
    }
    
    /// <summary>
    /// Enables reasoning tools (think/analyze) with the specified reasoning tool instance.
    /// </summary>
    public AgenTerraAgentBuilder WithReasoningTools(IReasoningTool reasoningTool)
    {
        _reasoningTool = reasoningTool;
        _options.EnableReasoningTools = true;
        return this;
    }
    
    /// <summary>
    /// Enables knowledge/document tools with the specified reader factory.
    /// </summary>
    public AgenTerraAgentBuilder WithKnowledgeTools(DocumentReaderFactory readerFactory)
    {
        _readerFactory = readerFactory;
        _options.EnableKnowledgeTools = true;
        return this;
    }
    
    /// <summary>
    /// Adds a custom AIFunction tool to the agent.
    /// </summary>
    public AgenTerraAgentBuilder WithTool(AIFunction tool)
    {
        _additionalTools.Add(tool);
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
        
        return new AgenTerraAgent(_chatClient, _options, tools);
    }
}
```

---

### Phase 4: DI Integration

#### Task 4.1: Extend ServiceCollectionExtensions
**File:** `src/AgenTerra.Core/ServiceCollectionExtensions.cs`

Add agent registration methods:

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

---

### Phase 5: Sample & Tests

#### Task 5.1: Create Agent Integration Sample
**File:** `samples/AgenTerra.Sample/AgentIntegrationSample.cs`

```csharp
namespace AgenTerra.Sample;

/// <summary>
/// Demonstrates AgenTerraAgent solving problems using reasoning tools.
/// </summary>
public static class AgentIntegrationSample
{
    public static async Task RunAsync()
    {
        Console.WriteLine("=== Agent Integration Sample ===");
        Console.WriteLine();
        
        // Note: Requires OPENAI_API_KEY environment variable
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrEmpty(apiKey))
        {
            Console.WriteLine("⚠️  OPENAI_API_KEY environment variable not set.");
            Console.WriteLine("Set it to run this sample with a real LLM.");
            Console.WriteLine();
            ShowMockExample();
            return;
        }
        
        // Create chat client
        var openAiClient = new OpenAIClient(apiKey);
        IChatClient chatClient = openAiClient.GetChatClient("gpt-4o-mini");
        
        // Create agent with reasoning tools
        var reasoningTool = new ReasoningTool();
        var readerFactory = new DocumentReaderFactory();
        
        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithName("Problem Solver")
            .WithInstructions("""
                You are a problem-solving assistant. When given complex problems:
                1. Use the 'think' tool to break down the problem step by step
                2. Use the 'analyze' tool to evaluate your progress
                3. Continue until you reach a final answer
                
                Always show your reasoning process using these tools.
                """)
            .WithReasoningTools(reasoningTool)
            .WithKnowledgeTools(readerFactory)
            .Build();
        
        Console.WriteLine($"Agent: {agent.Name}");
        Console.WriteLine($"Session: {agent.SessionId}");
        Console.WriteLine();
        
        // Ask agent to solve a problem
        var problem = "A farmer needs to cross a river with a fox, a chicken, and a bag of grain. " +
                      "The boat can only carry the farmer and one item. If left alone, the fox will eat " +
                      "the chicken, and the chicken will eat the grain. How can the farmer get everything across?";
        
        Console.WriteLine($"User: {problem}");
        Console.WriteLine();
        
        var response = await agent.ChatAsync(problem);
        
        Console.WriteLine($"Agent: {response}");
        Console.WriteLine();
        
        // Show reasoning history
        Console.WriteLine("=== Reasoning History ===");
        var history = reasoningTool.GetReasoningHistory(agent.SessionId);
        foreach (var step in history)
        {
            Console.WriteLine($"[{step.Type.ToUpper()}] {step.Title}");
            Console.WriteLine($"  Confidence: {step.Confidence:P0}");
            Console.WriteLine($"  {step.Content}");
            Console.WriteLine();
        }
    }
    
    private static void ShowMockExample()
    {
        Console.WriteLine("--- Mock Example (showing intended usage) ---");
        Console.WriteLine();
        Console.WriteLine("var agent = new AgenTerraAgentBuilder()");
        Console.WriteLine("    .WithChatClient(chatClient)");
        Console.WriteLine("    .WithReasoningTools(reasoningTool)");
        Console.WriteLine("    .WithKnowledgeTools(readerFactory)");
        Console.WriteLine("    .Build();");
        Console.WriteLine();
        Console.WriteLine("var response = await agent.ChatAsync(\"Solve this puzzle...\");");
    }
}
```

#### Task 5.2: Update Program.cs
**File:** `samples/AgenTerra.Sample/Program.cs`

Add option 4 for Agent Integration sample.

#### Task 5.3: Create Agent Tests
**File:** `tests/AgenTerra.Core.Tests/Agent/AgenTerraAgentBuilderTests.cs`

Test builder validation and configuration.

**File:** `tests/AgenTerra.Core.Tests/Agent/ReasoningToolFunctionsTests.cs`

Test that tool functions correctly invoke reasoning tool.

**File:** `tests/AgenTerra.Core.Tests/Agent/KnowledgeToolFunctionsTests.cs`

Test document reading tool function.

---

## Default System Instructions

When no custom instructions are provided, use these defaults that guide the agent to use reasoning tools effectively:

```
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
```

---

## Success Criteria

- [ ] `AgenTerraAgent` can be created with builder pattern
- [ ] Reasoning tools (`think`, `analyze`) work as `AIFunction` instances
- [ ] Knowledge tools (`read_document`) work as `AIFunction` instances
- [ ] Agent correctly processes tool calls in a loop until final response
- [ ] DI registration works with `AddAgenTerraAgent()`
- [ ] Sample demonstrates agent solving puzzle with reasoning
- [ ] All new code has XML documentation
- [ ] Unit tests cover builder, tool functions, and error cases
- [ ] Works with any `IChatClient` implementation

---

## Future Enhancements (Post-MVP)

1. **Streaming Support** - `ChatStreamAsync()` with `IAsyncEnumerable<string>`
2. **Conversation Persistence** - Auto-save/restore history via `IWorkflowStateStore`
3. **Tool Call Events** - Callbacks for monitoring tool usage
4. **Multi-Agent Support** - Agent-as-tool pattern for orchestration
5. **AgentOS/API Layer** - REST endpoints for agent interaction

---

## References

- [Microsoft.Extensions.AI](https://github.com/dotnet/extensions/tree/main/src/Libraries/Microsoft.Extensions.AI)
- [Microsoft Agent Framework](https://github.com/microsoft/agent-framework)
- [AgenTerra Gaps Analysis](../research/gaps.md)
- [Agno Reasoning Tools](https://github.com/agno-agi/agno/blob/main/agno/tools/reasoning.py)
