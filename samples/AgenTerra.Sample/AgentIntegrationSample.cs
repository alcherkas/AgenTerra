using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.Extensions.AI;
using OpenAI;

namespace AgenTerra.Sample;

/// <summary>
/// Demonstrates AgenTerraAgent solving problems using reasoning tools.
/// Shows how to create an LLM-powered agent that can use AgenTerra capabilities,
/// including streaming responses and conversation persistence.
/// </summary>
public static class AgentIntegrationSample
{
    /// <summary>
    /// Runs the agent integration demonstration.
    /// </summary>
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

        await RunWithOpenAIAsync(apiKey);
    }

    private static async Task RunWithOpenAIAsync(string apiKey)
    {
        // Create OpenAI chat client using Microsoft.Extensions.AI
        var openAiClient = new OpenAIClient(apiKey);
        IChatClient chatClient = openAiClient
            .GetChatClient("gpt-4o-mini")
            .AsIChatClient();

        // Create agent with reasoning and knowledge tools
        using var reasoningTool = new ReasoningTool();
        var readerFactory = new DocumentReaderFactory();
        using var stateStore = new InMemoryWorkflowStateStore();

        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithName("Problem Solver")
            .WithInstructions("""
                You are a problem-solving assistant with access to reasoning tools.
                
                When solving complex problems:
                1. Use the 'think' tool to break down the problem step by step
                2. Use the 'analyze' tool to evaluate your progress
                3. Continue reasoning until you reach a confident solution
                
                Always show your reasoning process using the available tools.
                Be thorough but efficient in your analysis.
                """)
            .WithReasoningTools(reasoningTool)
            .WithKnowledgeTools(readerFactory)
            .WithStateStore(stateStore)
            .Build();

        Console.WriteLine($"Agent Name: {agent.Name}");
        Console.WriteLine($"Session ID: {agent.SessionId}");
        Console.WriteLine($"Available Tools: {string.Join(", ", agent.Tools.Select(t => t.Name))}");
        Console.WriteLine();

        // Problem 1: Classic puzzle
        var puzzle = """
            A farmer needs to cross a river with a fox, a chicken, and a bag of grain.
            The boat can only carry the farmer and one item at a time.
            If left alone together:
            - The fox will eat the chicken
            - The chicken will eat the grain
            
            How can the farmer get everything safely across the river?
            """;

        Console.WriteLine("=== Problem: River Crossing Puzzle ===");
        Console.WriteLine(puzzle);
        Console.WriteLine();
        Console.WriteLine("Agent is thinking...");
        Console.WriteLine();

        try
        {
            var response = await agent.ChatAsync(puzzle);
            
            Console.WriteLine("=== Agent Response ===");
            Console.WriteLine(response);
            Console.WriteLine();

            // Show reasoning history
            Console.WriteLine("=== Reasoning History ===");
            var history = reasoningTool.GetReasoningHistory(agent.SessionId);
            
            if (history.Count == 0)
            {
                Console.WriteLine("(No reasoning steps recorded - agent may not have used tools)");
            }
            else
            {
                foreach (var step in history)
                {
                    Console.WriteLine($"[{step.Type.ToUpper()}] {step.Title}");
                    Console.WriteLine($"  Confidence: {step.Confidence:P0}");
                    Console.WriteLine($"  Time: {step.Timestamp:HH:mm:ss}");
                    Console.WriteLine($"  {step.Content}");
                    Console.WriteLine();
                }
            }

            // Demonstrate streaming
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
            Console.WriteLine();

            // Show conversation history
            Console.WriteLine("=== Conversation History ===");
            var conversationHistory = await agent.GetConversationHistoryAsync();
            Console.WriteLine($"Total messages in history: {conversationHistory.Count}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine();
            Console.WriteLine("Tip: Make sure your OpenAI API key is valid and has sufficient credits.");
        }
    }

    private static void ShowMockExample()
    {
        Console.WriteLine("--- Example Code (showing intended usage) ---");
        Console.WriteLine();
        Console.WriteLine("""
            // Create chat client (OpenAI, Azure, Anthropic, etc.)
            var openAiClient = new OpenAIClient(apiKey);
            IChatClient chatClient = openAiClient
                .GetChatClient("gpt-4o-mini")
                .AsIChatClient();
            
            // Create reasoning, knowledge, and state tools
            var reasoningTool = new ReasoningTool();
            var readerFactory = new DocumentReaderFactory();
            var stateStore = new InMemoryWorkflowStateStore();
            
            // Build the agent with persistence
            var agent = new AgenTerraAgentBuilder()
                .WithChatClient(chatClient)
                .WithName("Problem Solver")
                .WithInstructions("You are a problem-solving assistant...")
                .WithReasoningTools(reasoningTool)
                .WithKnowledgeTools(readerFactory)
                .WithStateStore(stateStore)
                .Build();
            
            // Chat with the agent
            var response = await agent.ChatAsync("Solve this puzzle...");
            
            // Stream responses
            await foreach (var update in agent.ChatStreamAsync("What is 2+2?"))
            {
                Console.Write(update.Text);
            }
            
            // View conversation history (persisted)
            var history = await agent.GetConversationHistoryAsync();
            
            // View reasoning history
            var reasoningHistory = reasoningTool.GetReasoningHistory(agent.SessionId);
            """);
        Console.WriteLine();
        Console.WriteLine("--- Using Dependency Injection ---");
        Console.WriteLine();
        Console.WriteLine("""
            // In your Startup/Program.cs:
            services.AddAgenTerraAgent(
                sp => new OpenAIClient(apiKey)
                    .GetChatClient("gpt-4o-mini")
                    .AsIChatClient(),
                options =>
                {
                    options.Name = "My Agent";
                    options.SystemInstructions = "You are a helpful assistant...";
                });
            
            // IWorkflowStateStore is auto-injected for conversation persistence
            
            // Then inject AgenTerraAgent where needed:
            public class MyService
            {
                private readonly AgenTerraAgent _agent;
                
                public MyService(AgenTerraAgent agent)
                {
                    _agent = agent;
                }
                
                public async Task<string> AskAsync(string question)
                {
                    return await _agent.ChatAsync(question);
                }
                
                public async IAsyncEnumerable<string> AskStreamingAsync(string question)
                {
                    await foreach (var update in _agent.ChatStreamAsync(question))
                    {
                        if (update.Text != null)
                            yield return update.Text;
                    }
                }
            }
            """);
    }
}
