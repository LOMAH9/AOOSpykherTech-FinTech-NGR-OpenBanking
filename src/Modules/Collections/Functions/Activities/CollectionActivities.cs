using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions;

public sealed class CollectionActivities
{
    private readonly IMediator _mediator;

    public CollectionActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(InitiateCollectionActivity))]
    public async Task<InitiateCollectionResult> InitiateCollectionActivity(
        [ActivityTrigger] InitiateCollectionCommand command,
        FunctionContext context)
    {
        // Durable replay safety: side-effecting business execution is isolated in activity functions only.
        return await _mediator.Send(command, context.CancellationToken);
    }
}
