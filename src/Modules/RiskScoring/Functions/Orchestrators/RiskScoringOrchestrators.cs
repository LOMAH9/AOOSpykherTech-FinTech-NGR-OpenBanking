using AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Functions.Orchestrators;

public sealed class RiskScoringOrchestrators
{
    [Function(nameof(RiskScoringWorkflowOrchestrator))]
    public Task<RiskScoringWorkflowResult> RiskScoringWorkflowOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<RiskScoringWorkflowCommand>() ?? throw new InvalidOperationException("Missing workflow input");
        return context.CallActivityAsync<RiskScoringWorkflowResult>(nameof(Activities.RiskScoringActivities.RiskScoringWorkflowActivity), command);
    }
}

