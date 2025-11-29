using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using Microsoft.Extensions.AI;
using OllamaSharp;

namespace AgenTerra.Sample;

/// <summary>
/// Demonstrates AgenTerraAgent using Ollama as a local LLM provider.
/// Shows how to create an agent with locally-running open-source models.
/// </summary>
public static class OllamaAgentSample
{
    /// <summary>
    /// Runs the Ollama agent integration demonstration.
    /// </summary>
    public static async Task RunAsync()
    {
        Console.WriteLine("=== Ollama Agent Integration Sample ===");
        Console.WriteLine();

        // Get Ollama configuration from environment variables (with defaults)
        var ollamaUrl = Environment.GetEnvironmentVariable("OLLAMA_URL") ?? "http://localhost:11434";
        var ollamaModel = Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? "llama3.2";

        Console.WriteLine($"Ollama URL: {ollamaUrl}");
        Console.WriteLine($"Model: {ollamaModel}");
        Console.WriteLine();
        Console.WriteLine("Supported models with tool calling: llama3.2, mistral, mixtral, qwen2.5");
        Console.WriteLine();

        try
        {
            await RunWithOllamaAsync(ollamaUrl, ollamaModel);
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"⚠️  Could not connect to Ollama at {ollamaUrl}");
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine();
            ShowSetupInstructions(ollamaUrl, ollamaModel);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error: {ex.Message}");
            Console.WriteLine();
            ShowSetupInstructions(ollamaUrl, ollamaModel);
        }
    }

    private static async Task RunWithOllamaAsync(string ollamaUrl, string modelName)
    {
        // Create Ollama chat client - OllamaApiClient implements IChatClient directly
        var uri = new Uri(ollamaUrl);
        IChatClient chatClient = new OllamaApiClient(uri, modelName);

        // Create agent with reasoning and knowledge tools
        using var reasoningTool = new ReasoningTool();
        var readerFactory = new DocumentReaderFactory();

        var agent = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithName("Local Problem Solver")
            .WithInstructions("""
                You are a problem-solving assistant running locally with access to reasoning tools.
                
                When solving complex problems:
                1. Use the 'think' tool to break down the problem step by step
                2. Use the 'analyze' tool to evaluate your progress
                3. Continue reasoning until you reach a confident solution
                
                Always show your reasoning process using the available tools.
                Be thorough but efficient in your analysis.
                """)
            .WithReasoningTools(reasoningTool)
            .WithKnowledgeTools(readerFactory)
            .Build();

        Console.WriteLine($"Agent Name: {agent.Name}");
        Console.WriteLine($"Session ID: {agent.SessionId}");
        Console.WriteLine($"Available Tools: {string.Join(", ", agent.Tools.Select(t => t.Name))}");
        Console.WriteLine();

        // Problem: Classic puzzle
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
        Console.WriteLine("Agent is thinking (this may take longer with local models)...");
        Console.WriteLine();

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
            Console.WriteLine();
            Console.WriteLine("Note: Some models have limited tool calling support.");
            Console.WriteLine("Try using llama3.2, mistral, or qwen2.5 for better tool support.");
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
    }

    private static void ShowSetupInstructions(string ollamaUrl, string modelName)
    {
        Console.WriteLine("--- Setup Instructions ---");
        Console.WriteLine();
        Console.WriteLine("1. Install Ollama:");
        Console.WriteLine("   macOS:   brew install ollama");
        Console.WriteLine("   Linux:   curl -fsSL https://ollama.com/install.sh | sh");
        Console.WriteLine("   Windows: Download from https://ollama.com/download");
        Console.WriteLine();
        Console.WriteLine("2. Start Ollama service:");
        Console.WriteLine("   ollama serve");
        Console.WriteLine();
        Console.WriteLine($"3. Pull a model with tool calling support:");
        Console.WriteLine($"   ollama pull {modelName}");
        Console.WriteLine();
        Console.WriteLine("4. (Optional) Set environment variables:");
        Console.WriteLine($"   export OLLAMA_URL=\"{ollamaUrl}\"");
        Console.WriteLine($"   export OLLAMA_MODEL=\"{modelName}\"");
        Console.WriteLine();
        Console.WriteLine("--- Example Code ---");
        Console.WriteLine();
        Console.WriteLine("""
            // Create Ollama chat client (implements IChatClient directly)
            var uri = new Uri("http://localhost:11434");
            IChatClient chatClient = new OllamaApiClient(uri, "llama3.2");
            
            // Build the agent - same pattern as OpenAI!
            var agent = new AgenTerraAgentBuilder()
                .WithChatClient(chatClient)
                .WithName("Local Problem Solver")
                .WithInstructions("You are a helpful assistant...")
                .WithReasoningTools(reasoningTool)
                .Build();
            
            // Chat with the local agent
            var response = await agent.ChatAsync("Solve this puzzle...");
            """);
        Console.WriteLine();
        Console.WriteLine("--- Provider Comparison ---");
        Console.WriteLine();
        Console.WriteLine("| Provider | Pros | Cons |");
        Console.WriteLine("|----------|------|------|");
        Console.WriteLine("| OpenAI   | Best quality, reliable tools | Costs money, requires API key |");
        Console.WriteLine("| Ollama   | Free, private, offline | Slower, limited tool support |");
    }
}
