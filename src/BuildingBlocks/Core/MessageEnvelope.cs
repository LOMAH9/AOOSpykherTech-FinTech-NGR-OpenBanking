namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Messaging;

public sealed record MessageEnvelope<TPayload>(
    string MessageId,
    string MessageType,
    string Version,
    string CorrelationId,
    string CausationId,
    DateTimeOffset OccurredAtUtc,
    string IdempotencyKey,
    TPayload Payload);
