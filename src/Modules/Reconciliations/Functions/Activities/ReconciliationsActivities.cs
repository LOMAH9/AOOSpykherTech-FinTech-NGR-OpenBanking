using AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Functions.Activities;

public sealed class ReconciliationsActivities
{
    private readonly IMediator _mediator;

    public ReconciliationsActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(ReconciliationsWorkflowActivity))]
    public Task<ReconciliationsWorkflowResult> ReconciliationsWorkflowActivity([ActivityTrigger] ReconciliationsWorkflowCommand command, FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}

