using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;

public sealed record InitiateCollectionCommand(
    string CollectionId,
    string MerchantId,
    decimal Amount,
    string Currency,
    string CustomerReference,
    string PaymentPurposeCode,
    string RemittanceReference,
    string IdempotencyKey,
    string ConsentId,
    string DebtorAccountNumber,
    string DebtorBankCode,
    string CreditorAccountNumber,
    string CreditorBankCode,
    string CorrelationId,
    string CausationId) : IRequest<InitiateCollectionResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "collections.initiate";
}

public sealed record InitiateCollectionResult(string CollectionId, string Status, string CorrelationId);
