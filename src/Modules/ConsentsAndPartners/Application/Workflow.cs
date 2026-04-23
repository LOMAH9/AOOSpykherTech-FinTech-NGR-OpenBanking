using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;

public sealed record ConsentsAndPartnersWorkflowCommand(
    string RequestId,
    string MerchantId,
    string Operation,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<ConsentsAndPartnersWorkflowResult>;

public sealed record ConsentsAndPartnersWorkflowResult(
    string RequestId,
    string Status,
    string OutboundQueue,
    string CorrelationId);

public interface IConsentsAndPartnersOutboundDispatcher
{
    Task DispatchAsync(ConsentsAndPartnersWorkflowCommand command, CancellationToken cancellationToken);
}

public sealed class ConsentsAndPartnersWorkflowCommandHandler : IRequestHandler<ConsentsAndPartnersWorkflowCommand, ConsentsAndPartnersWorkflowResult>
{
    private readonly IConsentsAndPartnersOutboundDispatcher _dispatcher;

    public ConsentsAndPartnersWorkflowCommandHandler(IConsentsAndPartnersOutboundDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public async Task<ConsentsAndPartnersWorkflowResult> Handle(ConsentsAndPartnersWorkflowCommand request, CancellationToken cancellationToken)
    {
        await _dispatcher.DispatchAsync(request, cancellationToken);
        return new ConsentsAndPartnersWorkflowResult(request.RequestId, "Accepted", "consents-partners-outbound", request.CorrelationId);
    }
}
