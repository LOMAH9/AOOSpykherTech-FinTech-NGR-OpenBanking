using AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Functions.Activities;

public sealed class PayoutsActivities
{
    private readonly IMediator _mediator;

    public PayoutsActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(PayoutsWorkflowActivity))]
    public Task<PayoutsWorkflowResult> PayoutsWorkflowActivity([ActivityTrigger] PayoutsWorkflowCommand command, FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}

