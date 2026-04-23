using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions;

public sealed class CollectionOrchestrators
{
    [Function(nameof(CollectionInitiationOrchestrator))]
    public async Task<InitiateCollectionResult> CollectionInitiationOrchestrator(
        [OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<InitiateCollectionCommand>()
            ?? throw new InvalidOperationException("Missing initiation command payload");

        return await context.CallActivityAsync<InitiateCollectionResult>(
            nameof(CollectionActivities.InitiateCollectionActivity),
            command);
    }

    [Function(nameof(CollectionRailCallbackOrchestrator))]
    public Task CollectionRailCallbackOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        return Task.CompletedTask;
    }
}
