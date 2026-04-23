using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Functions.Orchestrators;

public sealed class RailsOrchestrators
{
    [Function(nameof(RailsDispatchOrchestrator))]
    public Task<RailResponse> RailsDispatchOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<RoutePaymentCommand>() ?? throw new InvalidOperationException("Missing rails route command");
        return context.CallActivityAsync<RailResponse>(nameof(Activities.RailsActivities.RailsDispatchActivity), command);
    }
}
