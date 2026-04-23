using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Routing;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Functions.Activities;

public sealed class RailsActivities
{
    private readonly IMediator _mediator;
    private readonly IQueueMessagePublisher _publisher;

    public RailsActivities(IMediator mediator, IQueueMessagePublisher publisher)
    {
        _mediator = mediator;
        _publisher = publisher;
    }

    [Function(nameof(RailsDispatchActivity))]
    public async Task<AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical.RailResponse> RailsDispatchActivity(
        [ActivityTrigger] RoutePaymentCommand command,
        FunctionContext context)
    {
        var response = await _mediator.Send(command, context.CancellationToken);

        await _publisher.PublishAsync(
            "rails-outbound",
            response,
            new QueueMessageContext(command.CorrelationId, command.CausationId, command.IdempotencyKey, "rails.response", "v1"),
            context.CancellationToken);

        return response;
    }
}
