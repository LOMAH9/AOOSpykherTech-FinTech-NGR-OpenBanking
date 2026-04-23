namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Contracts;

public sealed record InitiateCollectionRequest(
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
    string CreditorBankCode);
