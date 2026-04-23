using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;

public sealed record RiskScoringWorkflowCommand(
    string RequestId,
    string MerchantId,
    string Operation,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<RiskScoringWorkflowResult>;

public sealed record RiskScoringWorkflowResult(
    string RequestId,
    string Status,
    string OutboundQueue,
    string CorrelationId);

public interface IRiskScoringOutboundDispatcher
{
    Task DispatchAsync(RiskScoringWorkflowCommand command, CancellationToken cancellationToken);
}

public sealed class RiskScoringWorkflowCommandHandler : IRequestHandler<RiskScoringWorkflowCommand, RiskScoringWorkflowResult>
{
    private readonly IRiskScoringOutboundDispatcher _dispatcher;

    public RiskScoringWorkflowCommandHandler(IRiskScoringOutboundDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<RiskScoringWorkflowResult> Handle(RiskScoringWorkflowCommand request, CancellationToken cancellationToken)
    {
        await _dispatcher.DispatchAsync(request, cancellationToken);
        return new RiskScoringWorkflowResult(request.RequestId, "Accepted", "risk-scoring-outbound", request.CorrelationId);
    }
}
