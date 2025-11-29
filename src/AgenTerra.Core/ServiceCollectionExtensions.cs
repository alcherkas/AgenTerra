using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;

namespace AgenTerra.Core;

/// <summary>
/// Extension methods for configuring AgenTerra services in an <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Adds AgenTerra core services to the specified <see cref="IServiceCollection"/>.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add services to.</param>
    /// <returns>The <see cref="IServiceCollection"/> so that additional calls can be chained.</returns>
    /// <remarks>
    /// Note: ReasoningTool and InMemoryWorkflowStateStore implement IDisposable and are registered as singletons.
    /// They will be automatically disposed when the DI container is disposed (typically on application shutdown).
    /// Ensure the application's service provider is properly disposed to release these resources.
    /// </remarks>
    public static IServiceCollection AddAgenTerra(this IServiceCollection services)
    {
        // Reasoning - Singleton for shared session management
        services.AddSingleton<IReasoningTool, ReasoningTool>();
        
        // State - Singleton for shared state storage
        services.AddSingleton<IWorkflowStateStore, InMemoryWorkflowStateStore>();
        
        // Knowledge - Singleton for shared factory with registered readers
        // The factory creates and manages its own document reader instances
        services.AddSingleton<DocumentReaderFactory>();
        
        return services;
    }

    /// <summary>
    /// Adds AgenTerra agent services with a configured chat client factory.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/> to add services to.</param>
    /// <param name="chatClientFactory">A factory function to create the chat client.</param>
    /// <param name="configureOptions">Optional action to configure agent options.</param>
    /// <returns>The <see cref="IServiceCollection"/> so that additional calls can be chained.</returns>
    /// <remarks>
    /// This method registers:
    /// <list type="bullet">
    /// <item>All core AgenTerra services via <see cref="AddAgenTerra"/></item>
    /// <item><see cref="AgenTerraAgent"/> as transient (each request gets a fresh conversation)</item>
    /// </list>
    /// The agent is registered as transient because each agent instance maintains its own conversation history.
    /// For shared conversation state across requests, consider using the <see cref="IWorkflowStateStore"/>.
    /// When an <see cref="IWorkflowStateStore"/> is registered (via AddAgenTerra), it will be automatically
    /// injected into the agent for conversation persistence.
    /// </remarks>
    public static IServiceCollection AddAgenTerraAgent(
        this IServiceCollection services,
        Func<IServiceProvider, IChatClient> chatClientFactory,
        Action<AgenTerraAgentOptions>? configureOptions = null)
    {
        if (chatClientFactory == null) throw new ArgumentNullException(nameof(chatClientFactory));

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

            // Auto-inject state store if registered
            var stateStore = sp.GetService<IWorkflowStateStore>();
            if (stateStore != null)
            {
                builder.WithStateStore(stateStore);
            }

            if (!string.IsNullOrWhiteSpace(options.SystemInstructions))
            {
                builder.WithInstructions(options.SystemInstructions);
            }
            else
            {
                builder.WithDefaultInstructions();
            }

            if (!string.IsNullOrWhiteSpace(options.SessionId))
            {
                builder.WithSessionId(options.SessionId);
            }

            return builder.Build();
        });

        return services;
    }
}
