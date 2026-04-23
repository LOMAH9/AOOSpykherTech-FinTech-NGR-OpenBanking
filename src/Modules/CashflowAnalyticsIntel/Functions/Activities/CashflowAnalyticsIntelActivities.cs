using AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Functions.Activities;

public sealed class CashflowAnalyticsIntelActivities
{
    private readonly IMediator _mediator;

    public CashflowAnalyticsIntelActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(CashflowAnalyticsIntelWorkflowActivity))]
    public Task<CashflowAnalyticsIntelWorkflowResult> CashflowAnalyticsIntelWorkflowActivity([ActivityTrigger] CashflowAnalyticsIntelWorkflowCommand command, FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}

