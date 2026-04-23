using AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Functions.Orchestrators;

public sealed class PayoutsOrchestrators
{
    [Function(nameof(PayoutsWorkflowOrchestrator))]
    public Task<PayoutsWorkflowResult> PayoutsWorkflowOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<PayoutsWorkflowCommand>() ?? throw new InvalidOperationException("Missing workflow input");
        return context.CallActivityAsync<PayoutsWorkflowResult>(nameof(Activities.PayoutsActivities.PayoutsWorkflowActivity), command);
    }
}

