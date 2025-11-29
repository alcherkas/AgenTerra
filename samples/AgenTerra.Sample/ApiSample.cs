using System.Net.Http.Json;
using System.Text.Json;

namespace AgenTerra.Sample;

/// <summary>
/// Demonstrates calling the AgenTerra API endpoints programmatically.
/// This sample shows how to interact with the API for chat, sessions, and document reading.
/// </summary>
/// <remarks>
/// Prerequisites: The AgenTerra.Api must be running on http://localhost:5000
/// Start it with: dotnet run --project src/AgenTerra.Api
/// </remarks>
public static class ApiSample
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    public static async Task RunAsync()
    {
        Console.WriteLine("=== AgenTerra API Sample ===");
        Console.WriteLine();
        Console.WriteLine("This sample demonstrates calling the AgenTerra REST API.");
        Console.WriteLine("Make sure the API is running on http://localhost:5000 first.");
        Console.WriteLine();

        using var client = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5000"),
            Timeout = TimeSpan.FromMinutes(2)
        };

        try
        {
            // 1. Health check
            await DemoHealthCheck(client);

            // 2. Get API info
            await DemoApiInfo(client);

            // 3. Get supported formats
            await DemoSupportedFormats(client);

            // 4. Chat with agent
            await DemoChatWithAgent(client);

            // 5. Session management
            await DemoSessionManagement(client);
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"Error connecting to API: {ex.Message}");
            Console.WriteLine();
            Console.WriteLine("Make sure the AgenTerra API is running:");
            Console.WriteLine("  dotnet run --project src/AgenTerra.Api");
        }
    }

    private static async Task DemoHealthCheck(HttpClient client)
    {
        Console.WriteLine("--- 1. Health Check ---");
        
        var response = await client.GetAsync("/api/health");
        var content = await response.Content.ReadAsStringAsync();
        var json = JsonSerializer.Deserialize<JsonElement>(content, JsonOptions);
        
        Console.WriteLine($"Status: {response.StatusCode}");
        Console.WriteLine($"Response: {JsonSerializer.Serialize(json, JsonOptions)}");
        Console.WriteLine();
    }

    private static async Task DemoApiInfo(HttpClient client)
    {
        Console.WriteLine("--- 2. API Info ---");
        
        var response = await client.GetAsync("/api/info");
        var content = await response.Content.ReadAsStringAsync();
        var json = JsonSerializer.Deserialize<JsonElement>(content, JsonOptions);
        
        Console.WriteLine($"Response: {JsonSerializer.Serialize(json, JsonOptions)}");
        Console.WriteLine();
    }

    private static async Task DemoSupportedFormats(HttpClient client)
    {
        Console.WriteLine("--- 3. Supported Document Formats ---");
        
        var response = await client.GetAsync("/api/documents/supported-formats");
        var content = await response.Content.ReadAsStringAsync();
        var json = JsonSerializer.Deserialize<JsonElement>(content, JsonOptions);
        
        Console.WriteLine($"Response: {JsonSerializer.Serialize(json, JsonOptions)}");
        Console.WriteLine();
    }

    private static async Task DemoChatWithAgent(HttpClient client)
    {
        Console.WriteLine("--- 4. Chat with Agent ---");
        
        var sessionId = Guid.NewGuid().ToString();
        Console.WriteLine($"Session ID: {sessionId}");
        Console.WriteLine();

        // First message
        var request1 = new { message = "What is 15 + 27?", sessionId };
        Console.WriteLine($"User: {request1.message}");
        
        var response1 = await client.PostAsJsonAsync("/api/agent/chat", request1);
        var content1 = await response1.Content.ReadAsStringAsync();
        
        if (response1.IsSuccessStatusCode)
        {
            var json1 = JsonSerializer.Deserialize<JsonElement>(content1, JsonOptions);
            var agentResponse = json1.GetProperty("response").GetString();
            Console.WriteLine($"Agent: {agentResponse}");
            
            // Check for reasoning steps
            if (json1.TryGetProperty("reasoningSteps", out var steps) && steps.ValueKind != JsonValueKind.Null)
            {
                Console.WriteLine($"Reasoning steps: {steps.GetArrayLength()}");
            }
        }
        else
        {
            Console.WriteLine($"Error: {response1.StatusCode}");
            Console.WriteLine(content1);
        }

        Console.WriteLine();

        // Follow-up message (same session)
        var request2 = new { message = "Now multiply that result by 2", sessionId };
        Console.WriteLine($"User: {request2.message}");
        
        var response2 = await client.PostAsJsonAsync("/api/agent/chat", request2);
        var content2 = await response2.Content.ReadAsStringAsync();
        
        if (response2.IsSuccessStatusCode)
        {
            var json2 = JsonSerializer.Deserialize<JsonElement>(content2, JsonOptions);
            var agentResponse = json2.GetProperty("response").GetString();
            Console.WriteLine($"Agent: {agentResponse}");
        }
        else
        {
            Console.WriteLine($"Error: {response2.StatusCode}");
            Console.WriteLine(content2);
        }

        Console.WriteLine();
    }

    private static async Task DemoSessionManagement(HttpClient client)
    {
        Console.WriteLine("--- 5. Session Management ---");
        
        var sessionId = "demo-session-" + DateTime.Now.Ticks;
        
        // Try to get a non-existent session
        Console.WriteLine($"Getting session '{sessionId}' (should return 404)...");
        var response1 = await client.GetAsync($"/api/sessions/{sessionId}");
        Console.WriteLine($"Status: {response1.StatusCode}");
        Console.WriteLine();

        // Get reasoning history (empty for new session)
        Console.WriteLine($"Getting reasoning history for '{sessionId}'...");
        var response2 = await client.GetAsync($"/api/sessions/{sessionId}/reasoning");
        var content2 = await response2.Content.ReadAsStringAsync();
        var json2 = JsonSerializer.Deserialize<JsonElement>(content2, JsonOptions);
        Console.WriteLine($"Response: {JsonSerializer.Serialize(json2, JsonOptions)}");
        Console.WriteLine();
    }
}
