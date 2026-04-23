namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.OpenBankingNg;

public sealed record OpenBankingNgPaymentRequest(
    string RequestId,
    decimal Amount,
    string Currency,
    string DebtorAccountNumber,
    string DebtorBankCode,
    string CreditorAccountNumber,
    string CreditorBankCode,
    string Narration);

public sealed record OpenBankingNgPaymentResponse(
    string RequestId,
    string Status,
    string Message,
    string? ProviderReference);

public sealed class OpenBankingNgApiOptions
{
    public const string SectionName = "Rails:OpenBankingNg";

    public string BaseUrl { get; init; } = string.Empty;
    public string PaymentsPath { get; init; } = "/api/v1/payments";
    public string AccessToken { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
}
