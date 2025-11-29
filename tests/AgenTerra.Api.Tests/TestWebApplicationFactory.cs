using AgenTerra.Core.Agent;
using AgenTerra.Core.Knowledge;
using AgenTerra.Core.Reasoning;
using AgenTerra.Core.State;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;

namespace AgenTerra.Api.Tests;

/// <summary>
/// Custom WebApplicationFactory for API integration tests.
/// Configures mock services for testing without requiring real OpenAI API.
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public IChatClient MockChatClient { get; } = Substitute.For<IChatClient>();
    public IReasoningTool MockReasoningTool { get; } = Substitute.For<IReasoningTool>();
    public IWorkflowStateStore MockStateStore { get; } = Substitute.For<IWorkflowStateStore>();
    public DocumentReaderFactory DocumentReaderFactory { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove existing registrations
            var chatClientDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IChatClient));
            if (chatClientDescriptor != null)
                services.Remove(chatClientDescriptor);

            var reasoningToolDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IReasoningTool));
            if (reasoningToolDescriptor != null)
                services.Remove(reasoningToolDescriptor);

            var stateStoreDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IWorkflowStateStore));
            if (stateStoreDescriptor != null)
                services.Remove(stateStoreDescriptor);

            var documentReaderDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(DocumentReaderFactory));
            if (documentReaderDescriptor != null)
                services.Remove(documentReaderDescriptor);

            var agentFactoryDescriptor = services.FirstOrDefault(d => 
                d.ServiceType == typeof(Func<string?, string?, IChatClient, AgenTerraAgent>));
            if (agentFactoryDescriptor != null)
                services.Remove(agentFactoryDescriptor);

            // Add mock services
            services.AddSingleton(MockChatClient);
            services.AddSingleton(MockReasoningTool);
            services.AddSingleton(MockStateStore);
            services.AddSingleton(DocumentReaderFactory);

            // Add test agent factory
            services.AddSingleton<Func<string?, string?, IChatClient, AgenTerraAgent>>(sp =>
            {
                var reasoningTool = sp.GetRequiredService<IReasoningTool>();
                var docReaderFactory = sp.GetRequiredService<DocumentReaderFactory>();

                return (sessionId, systemPrompt, chatClient) =>
                {
                    var agentBuilder = new AgenTerraAgentBuilder()
                        .WithChatClient(chatClient)
                        .WithName("Test Agent")
                        .WithReasoningTools(reasoningTool)
                        .WithKnowledgeTools(docReaderFactory);

                    if (!string.IsNullOrWhiteSpace(sessionId))
                        agentBuilder.WithSessionId(sessionId);

                    if (!string.IsNullOrWhiteSpace(systemPrompt))
                        agentBuilder.WithInstructions(systemPrompt);
                    else
                        agentBuilder.WithDefaultInstructions();

                    return agentBuilder.Build();
                };
            });
        });

        builder.UseEnvironment("Testing");
    }
}
