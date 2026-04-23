using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Functions.Activities;

public sealed class ConsentsAndPartnersActivities
{
    private readonly IMediator _mediator;

    public ConsentsAndPartnersActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(ConsentsAndPartnersWorkflowActivity))]
    public Task<ConsentsAndPartnersWorkflowResult> ConsentsAndPartnersWorkflowActivity([ActivityTrigger] ConsentsAndPartnersWorkflowCommand command, FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}

