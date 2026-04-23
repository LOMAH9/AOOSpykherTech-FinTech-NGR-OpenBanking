namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Adapters.Paystack;

public sealed record PaystackTransferRequest(
    string Reference,
    decimal Amount,
    string Currency,
    string Source,
    string Recipient,
    string Reason);

public sealed record PaystackTransferResponse(
    string Reference,
    string Status,
    string Message,
    string? TransferCode);

public sealed class PaystackApiOptions
{
    public const string SectionName = "Rails:Paystack";

    public string BaseUrl { get; init; } = string.Empty;
    public string TransfersPath { get; init; } = "/transfer";
    public string SecretKey { get; init; } = string.Empty;
    public string Source { get; init; } = "balance";
    public int TimeoutSeconds { get; init; } = 30;
}
