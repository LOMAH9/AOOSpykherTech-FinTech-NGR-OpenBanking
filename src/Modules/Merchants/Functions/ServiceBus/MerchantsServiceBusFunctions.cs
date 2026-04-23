using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Functions.ServiceBus;

public sealed class MerchantsServiceBusFunctions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Function("MerchantsInboundQueue")]
    public async Task InboundQueueAsync(
        [ServiceBusTrigger("merchants/inbound", Connection = "ServiceBusConnection")] string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<StartRequest>(message, JsonOptions) ?? BuildFallbackPayload();

        var command = new StartMerchantOnboardingCommand(
            payload.OnboardingId ?? Guid.NewGuid().ToString("N"),
            payload.MerchantId ?? "queue-merchant",
            new MerchantIdentityData(
                payload.Identity.LegalEntityName,
                payload.Identity.RcNumber,
                payload.Identity.Tin,
                payload.Identity.Bvn,
                payload.Identity.Nin,
                payload.Identity.ContactEmail,
                payload.Identity.ContactPhone,
                payload.Identity.RegisteredAddress,
                payload.Identity.MerchantCategoryCode),
            new MerchantSettlementProfile(
                payload.Settlement.AccountNumber,
                payload.Settlement.BankCode,
                payload.Settlement.AccountName),
            payload.Documents.Select(d => new MerchantOnboardingDocument(d.DocumentType, d.DocumentReference, d.Checksum)).ToArray(),
            payload.InitiatedBy,
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"),
            Guid.NewGuid().ToString("N"));

        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(Orchestrators.MerchantsOrchestrators.MerchantOnboardingOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    private static StartRequest BuildFallbackPayload()
    {
        return new StartRequest(
            OnboardingId: Guid.NewGuid().ToString("N"),
            MerchantId: "queue-merchant",
            Identity: new IdentityPayload(
                "Queue Merchant Ltd",
                "RC-000123",
                "1234567890",
                "12345678901",
                null,
                "merchant@example.ng",
                "08000000000",
                "Lagos, Nigeria",
                "6012"),
            Settlement: new SettlementPayload("0123456789", "999", "Queue Merchant Ltd"),
            Documents:
            [
                new DocumentPayload("government-id", "blob://merchant/id.pdf", "abc1234567890def"),
                new DocumentPayload("proof-of-address", "blob://merchant/address.pdf", "def1234567890abc")
            ],
            InitiatedBy: "system");
    }

    private sealed record StartRequest(
        string? OnboardingId,
        string? MerchantId,
        IdentityPayload Identity,
        SettlementPayload Settlement,
        IReadOnlyCollection<DocumentPayload> Documents,
        string InitiatedBy);

    private sealed record IdentityPayload(
        string LegalEntityName,
        string RcNumber,
        string Tin,
        string Bvn,
        string? Nin,
        string ContactEmail,
        string ContactPhone,
        string RegisteredAddress,
        string MerchantCategoryCode);

    private sealed record SettlementPayload(
        string AccountNumber,
        string BankCode,
        string AccountName);

    private sealed record DocumentPayload(
        string DocumentType,
        string DocumentReference,
        string Checksum);
}
