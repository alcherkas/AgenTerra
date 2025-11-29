using AgenTerra.Api.Models;
using System.Reflection;

namespace AgenTerra.Api.Endpoints;

/// <summary>
/// Health check and info endpoints.
/// </summary>
public static class HealthEndpoints
{
    /// <summary>
    /// Maps health and info endpoints to the application.
    /// </summary>
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", GetHealth)
            .WithTags("Health")
            .WithName("Health")
            .WithDescription("Health check endpoint")
            .Produces<HealthResponse>(StatusCodes.Status200OK);

        app.MapGet("/api/info", GetInfo)
            .WithTags("Health")
            .WithName("Info")
            .WithDescription("Get API and agent configuration info")
            .Produces<InfoResponse>(StatusCodes.Status200OK);

        return app;
    }

    private static IResult GetHealth()
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "1.0.0";

        return Results.Ok(new HealthResponse
        {
            Status = "healthy",
            Timestamp = DateTime.UtcNow,
            Version = version
        });
    }

    private static IResult GetInfo(IConfiguration configuration)
    {
        var version = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? "1.0.0";

        var provider = configuration["LLM:Provider"] 
            ?? Environment.GetEnvironmentVariable("LLM_PROVIDER") 
            ?? "openai";

        var model = provider.ToLowerInvariant() == "ollama"
            ? configuration["Ollama:Model"] ?? Environment.GetEnvironmentVariable("OLLAMA_MODEL") ?? "llama3.2"
            : configuration["OpenAI:Model"] ?? "gpt-4o-mini";

        return Results.Ok(new InfoResponse
        {
            Name = "AgenTerra",
            Version = version,
            Features = new FeaturesInfo
            {
                Reasoning = true,
                DocumentReading = true,
                SessionState = true
            },
            LlmProvider = provider,
            LlmModel = model
        });
    }
}
