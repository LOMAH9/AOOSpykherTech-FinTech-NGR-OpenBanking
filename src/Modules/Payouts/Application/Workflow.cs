using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;

public sealed record PayoutsWorkflowCommand(
    string RequestId,
    string MerchantId,
    string Operation,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<PayoutsWorkflowResult>;

public sealed record PayoutsWorkflowResult(
    string RequestId,
    string Status,
    string OutboundQueue,
    string CorrelationId);

public interface IPayoutsOutboundDispatcher
{
    Task DispatchAsync(PayoutsWorkflowCommand command, CancellationToken cancellationToken);
}

public sealed class PayoutsWorkflowCommandHandler : IRequestHandler<PayoutsWorkflowCommand, PayoutsWorkflowResult>
{
    private readonly IPayoutsOutboundDispatcher _dispatcher;

    public PayoutsWorkflowCommandHandler(IPayoutsOutboundDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<PayoutsWorkflowResult> Handle(PayoutsWorkflowCommand request, CancellationToken cancellationToken)
    {
        await _dispatcher.DispatchAsync(request, cancellationToken);
        return new PayoutsWorkflowResult(request.RequestId, "Accepted", "payouts-outbound", request.CorrelationId);
    }
}
