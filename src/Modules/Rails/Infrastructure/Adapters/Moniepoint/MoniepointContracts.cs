namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Moniepoint;

public sealed record MoniepointPaymentRequest(
    string Reference,
    decimal Amount,
    string Currency,
    string SourceAccountNumber,
    string SourceBankCode,
    string DestinationAccountNumber,
    string DestinationBankCode,
    string Narration);

public sealed record MoniepointPaymentResponse(
    string Reference,
    string Status,
    string Message,
    string? SessionId);

public sealed class MoniepointApiOptions
{
    public const string SectionName = "Rails:Moniepoint";

    public string BaseUrl { get; init; } = string.Empty;
    public string PaymentsPath { get; init; } = "/api/v1/transfers";
    public string ApiKey { get; init; } = string.Empty;
    public int TimeoutSeconds { get; init; } = 30;
}
