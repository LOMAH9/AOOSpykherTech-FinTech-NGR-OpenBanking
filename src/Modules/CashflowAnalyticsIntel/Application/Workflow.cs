using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;

public sealed record CashflowAnalyticsIntelWorkflowCommand(
    string RequestId,
    string MerchantId,
    string Operation,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<CashflowAnalyticsIntelWorkflowResult>;

public sealed record CashflowAnalyticsIntelWorkflowResult(
    string RequestId,
    string Status,
    string OutboundQueue,
    string CorrelationId);

public interface ICashflowAnalyticsIntelOutboundDispatcher
{
    Task DispatchAsync(CashflowAnalyticsIntelWorkflowCommand command, CancellationToken cancellationToken);
}

public sealed class CashflowAnalyticsIntelWorkflowCommandHandler : IRequestHandler<CashflowAnalyticsIntelWorkflowCommand, CashflowAnalyticsIntelWorkflowResult>
{
    private readonly ICashflowAnalyticsIntelOutboundDispatcher _dispatcher;

    public CashflowAnalyticsIntelWorkflowCommandHandler(ICashflowAnalyticsIntelOutboundDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<CashflowAnalyticsIntelWorkflowResult> Handle(CashflowAnalyticsIntelWorkflowCommand request, CancellationToken cancellationToken)
    {
        await _dispatcher.DispatchAsync(request, cancellationToken);
        return new CashflowAnalyticsIntelWorkflowResult(request.RequestId, "Accepted", "cashflow-intel-outbound", request.CorrelationId);
    }
}
