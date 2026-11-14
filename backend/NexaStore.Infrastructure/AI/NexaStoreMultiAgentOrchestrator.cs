using Microsoft.Extensions.Logging;
using NexaStore.Application.AI;
using System.Runtime.CompilerServices;

namespace NexaStore.Infrastructure.AI
{
    public sealed class NexaStoreMultiAgentOrchestrator(
        MultiAgentOptions options,
        NexaStoreAgentCatalog catalog,
        IAgentRouter router,
        IAgentHarness harness,
        ILogger<NexaStoreMultiAgentOrchestrator> logger) : INexaAssistantService
    {
        public async IAsyncEnumerable<AssistantStreamUpdate> StreamResponseAsync(
            IReadOnlyList<AssistantMessageDto> messages,
            string responseStyle = "balanced",
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var route = router.Route(messages);
            var specialist = catalog.GetRequired(route.AgentId);
            var handoff = new AgentHandoffDto(
                options.OrchestratorName,
                specialist.Name,
                route.Intent,
                route.ReasonCode);

            logger.LogInformation(
                "{OrchestratorName} handling request to {SpecialistAgent}. Intent {Intent}, reason {ReasonCode}",
                options.OrchestratorName,
                specialist.Name,
                route.Intent,
                route.ReasonCode);
            yield return AssistantStreamUpdate.AgentHandoff(handoff);

            var handoffCount = 1;
            if (handoffCount > options.MaximumHandoffs)
            {
                throw new InvalidOperationException(
                    $"Multi-agent handoff limit of {options.MaximumHandoffs} was exceeded.");
            }
            await foreach (var update in harness.RunAsync(
                specialist,
                new AgentRunRequest(messages, responseStyle),
                cancellationToken))
            {
                yield return update;
            }
        }
    }
}

