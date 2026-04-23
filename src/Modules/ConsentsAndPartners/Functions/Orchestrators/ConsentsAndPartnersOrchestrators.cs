using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Functions.Orchestrators;

public sealed class ConsentsAndPartnersOrchestrators
{
    [Function(nameof(ConsentsAndPartnersWorkflowOrchestrator))]
    public Task<ConsentsAndPartnersWorkflowResult> ConsentsAndPartnersWorkflowOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<ConsentsAndPartnersWorkflowCommand>() ?? throw new InvalidOperationException("Missing workflow input");
        return context.CallActivityAsync<ConsentsAndPartnersWorkflowResult>(nameof(Activities.ConsentsAndPartnersActivities.ConsentsAndPartnersWorkflowActivity), command);
    }
}

