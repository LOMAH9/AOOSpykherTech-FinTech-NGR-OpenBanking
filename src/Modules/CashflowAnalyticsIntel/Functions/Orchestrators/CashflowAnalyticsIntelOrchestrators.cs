using AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Functions.Orchestrators;

public sealed class CashflowAnalyticsIntelOrchestrators
{
    [Function(nameof(CashflowAnalyticsIntelWorkflowOrchestrator))]
    public Task<CashflowAnalyticsIntelWorkflowResult> CashflowAnalyticsIntelWorkflowOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<CashflowAnalyticsIntelWorkflowCommand>() ?? throw new InvalidOperationException("Missing workflow input");
        return context.CallActivityAsync<CashflowAnalyticsIntelWorkflowResult>(nameof(Activities.CashflowAnalyticsIntelActivities.CashflowAnalyticsIntelWorkflowActivity), command);
    }
}

