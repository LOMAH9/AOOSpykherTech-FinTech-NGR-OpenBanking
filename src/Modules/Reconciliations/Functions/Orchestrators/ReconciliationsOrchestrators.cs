using AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Functions.Orchestrators;

public sealed class ReconciliationsOrchestrators
{
    [Function(nameof(ReconciliationsWorkflowOrchestrator))]
    public Task<ReconciliationsWorkflowResult> ReconciliationsWorkflowOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<ReconciliationsWorkflowCommand>() ?? throw new InvalidOperationException("Missing workflow input");
        return context.CallActivityAsync<ReconciliationsWorkflowResult>(nameof(Activities.ReconciliationsActivities.ReconciliationsWorkflowActivity), command);
    }
}

