using AgenTerra.Api.Endpoints;
using AgenTerra.Core;
using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.Extensions.AI;
using OllamaSharp;
using OpenAI;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(
                builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() 
                ?? ["http://localhost:3000", "http://localhost:5173", "http://localhost:5174"])
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

// Add AgenTerra core services
builder.Services.AddAgenTerra();

// Register IChatClient - supports both OpenAI and Ollama
builder.Services.AddSingleton<IChatClient>(sp =>
{
    var provider = builder.Configuration["LLM:Provider"] 
        ?? Environment.GetEnvironmentVariable("LLM_PROVIDER") 
        ?? "openai";

    return provider.ToLowerInvariant() switch
    {
        "ollama" => CreateOllamaChatClient(builder.Configuration),
        "openai" => CreateOpenAIChatClient(builder.Configuration),
        _ => throw new InvalidOperationException($"Unknown LLM provider: {provider}. Supported: 'openai', 'ollama'")
    };
});

static IChatClient CreateOpenAIChatClient(IConfiguration configuration)
{
    var apiKey = configuration["OpenAI:ApiKey"] 
        ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
        ?? throw new InvalidOperationException(
            "OpenAI API key not configured. Set 'OpenAI:ApiKey' in configuration or OPENAI_API_KEY environment variable.");
    
    var model = configuration["OpenAI:Model"] ?? "gpt-4o-mini";
    var client = new OpenAIClient(apiKey);
    return client.GetChatClient(model).AsIChatClient();
}

static IChatClient CreateOllamaChatClient(IConfiguration configuration)
{
    var endpoint = configuration["Ollama:Endpoint"] 
        ?? Environment.GetEnvironmentVariable("OLLAMA_URL") 
        ?? "http://localhost:11434";
    
    var model = configuration["Ollama:Model"] 
        ?? Environment.GetEnvironmentVariable("OLLAMA_MODEL") 
        ?? "llama3.2";

    var uri = new Uri(endpoint);
    return new OllamaApiClient(uri, model);
}

// Register agent factory
builder.Services.AddSingleton<Func<string?, string?, IChatClient, AgenTerraAgent>>(sp =>
{
    var reasoningTool = sp.GetRequiredService<IReasoningTool>();
    var documentReaderFactory = sp.GetRequiredService<DocumentReaderFactory>();
    var stateStore = sp.GetRequiredService<IWorkflowStateStore>();
    
    return (sessionId, systemPrompt, chatClient) =>
    {
        var agentBuilder = new AgenTerraAgentBuilder()
            .WithChatClient(chatClient)
            .WithName("AgenTerra Assistant")
            .WithReasoningTools(reasoningTool)
            .WithKnowledgeTools(documentReaderFactory)
            .WithStateStore(stateStore);

        if (!string.IsNullOrWhiteSpace(sessionId))
        {
            agentBuilder.WithSessionId(sessionId);
        }

        if (!string.IsNullOrWhiteSpace(systemPrompt))
        {
            agentBuilder.WithInstructions(systemPrompt);
        }
        else
        {
            agentBuilder.WithDefaultInstructions();
        }

        return agentBuilder.Build();
    };
});

var app = builder.Build();

// Configure middleware
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

// Map endpoints
app.MapAgentEndpoints();
app.MapSessionEndpoints();
app.MapDocumentEndpoints();
app.MapHealthEndpoints();

// Redirect root to Swagger UI for API exploration
app.MapGet("/", () => Results.Redirect("/swagger"))
    .ExcludeFromDescription();

app.Run();

// Make Program class accessible for integration tests
public partial class Program { }
