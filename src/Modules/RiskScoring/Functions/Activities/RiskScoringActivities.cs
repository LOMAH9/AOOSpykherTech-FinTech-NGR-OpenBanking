using AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Functions.Activities;

public sealed class RiskScoringActivities
{
    private readonly IMediator _mediator;

    public RiskScoringActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(RiskScoringWorkflowActivity))]
    public Task<RiskScoringWorkflowResult> RiskScoringWorkflowActivity([ActivityTrigger] RiskScoringWorkflowCommand command, FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}

