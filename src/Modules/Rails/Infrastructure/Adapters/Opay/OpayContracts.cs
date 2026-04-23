namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Opay;

public sealed record OpayPaymentRequest(
    string MerchantId,
    string Reference,
    decimal Amount,
    string Currency,
    string PayerAccountNumber,
    string PayerBankCode,
    string BeneficiaryAccountNumber,
    string BeneficiaryBankCode,
    string Narration);

public sealed record OpayPaymentResponse(
    string Reference,
    string Status,
    string Message,
    string? TransactionId);

public sealed class OpayApiOptions
{
    public const string SectionName = "Rails:Opay";

    public string BaseUrl { get; init; } = string.Empty;
    public string PaymentsPath { get; init; } = "/api/v1/open-banking/payments";
    public string MerchantId { get; init; } = string.Empty;
    public string ApiKey { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
}
