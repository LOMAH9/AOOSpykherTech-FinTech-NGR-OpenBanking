using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Services;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;

public sealed class InitiateCollectionCommandHandler : IRequestHandler<InitiateCollectionCommand, InitiateCollectionResult>
{
    private readonly ICollectionRepository _collectionRepository;
    private readonly ICollectionRailDispatchGateway _dispatchGateway;
    private readonly ICollectionAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public InitiateCollectionCommandHandler(
        ICollectionRepository collectionRepository,
        ICollectionRailDispatchGateway dispatchGateway,
        ICollectionAuditSink auditSink,
        ISystemClock clock)
    {
        _collectionRepository = collectionRepository;
        _dispatchGateway = dispatchGateway;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<InitiateCollectionResult> Handle(InitiateCollectionCommand request, CancellationToken cancellationToken)
    {
        var aggregate = CollectionAggregate.Create(
            request.CollectionId,
            request.MerchantId,
            request.Amount,
            request.Currency,
            request.CustomerReference,
            request.PaymentPurposeCode,
            request.RemittanceReference,
            request.CorrelationId,
            request.CausationId,
            request.IdempotencyKey,
            _clock.UtcNow);

        await _collectionRepository.AddAsync(aggregate, cancellationToken);

        var routingContext = new RoutingContext(
            Country: "NG",
            Currency: request.Currency,
            RealTimeRequired: true,
            LegacyFallbackAllowed: true);

        var instruction = new PaymentInstruction(
            InstructionId: request.CollectionId,
            Amount: request.Amount,
            Currency: request.Currency,
            Debtor: new AccountReference("NUBAN", request.DebtorAccountNumber, request.DebtorBankCode),
            Creditor: new AccountReference("NUBAN", request.CreditorAccountNumber, request.CreditorBankCode));

        var railRequest = new RailRequest(
            RequestId: request.CollectionId,
            RailCode: "AUTO",
            Instruction: instruction,
            RoutingContext: routingContext);

        await _dispatchGateway.DispatchToRailsAsync(
            railRequest,
            request.CorrelationId,
            request.CausationId,
            request.IdempotencyKey,
            cancellationToken);

        aggregate.MarkDispatched("AUTO", _clock.UtcNow);
        await _collectionRepository.UpdateAsync(aggregate, cancellationToken);

        var auditEvent = new AuditEvent(
            EventId: Guid.NewGuid().ToString("N"),
            EventType: "collections.dispatched",
            OccurredAtUtc: _clock.UtcNow,
            CorrelationId: request.CorrelationId,
            Hash: Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(request.CollectionId + request.CorrelationId))));

        await _auditSink.WriteAuditAsync(auditEvent, cancellationToken);

        return new InitiateCollectionResult(request.CollectionId, aggregate.Status.ToString(), request.CorrelationId);
    }
}
