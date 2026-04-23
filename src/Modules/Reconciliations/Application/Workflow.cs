using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;

public sealed record ReconciliationsWorkflowCommand(
    string RequestId,
    string MerchantId,
    string Operation,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<ReconciliationsWorkflowResult>;

public sealed record ReconciliationsWorkflowResult(
    string RequestId,
    string Status,
    string OutboundQueue,
    string CorrelationId);

public interface IReconciliationsOutboundDispatcher
{
    Task DispatchAsync(ReconciliationsWorkflowCommand command, CancellationToken cancellationToken);
}

public sealed class ReconciliationsWorkflowCommandHandler : IRequestHandler<ReconciliationsWorkflowCommand, ReconciliationsWorkflowResult>
{
    private readonly IReconciliationsOutboundDispatcher _dispatcher;

    public ReconciliationsWorkflowCommandHandler(IReconciliationsOutboundDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<ReconciliationsWorkflowResult> Handle(ReconciliationsWorkflowCommand request, CancellationToken cancellationToken)
    {
        await _dispatcher.DispatchAsync(request, cancellationToken);
        return new ReconciliationsWorkflowResult(request.RequestId, "Accepted", "reconciliations-outbound", request.CorrelationId);
    }
}
