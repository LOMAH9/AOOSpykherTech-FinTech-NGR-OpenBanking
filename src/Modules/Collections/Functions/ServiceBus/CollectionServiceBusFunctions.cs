using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Commands;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Functions;

public sealed class CollectionServiceBusFunctions
{
    private readonly IQueueMessagePublisher _publisher;
    private readonly ILogger<CollectionServiceBusFunctions> _logger;

    public CollectionServiceBusFunctions(IQueueMessagePublisher publisher, ILogger<CollectionServiceBusFunctions> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    [Function("CollectionsInboundListener")]
    public async Task ProcessCollectionsInboundAsync(
        [ServiceBusTrigger("collections-inbound", Connection = "ServiceBusConnection")]
        string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        var payload = JsonSerializer.Deserialize<CollectionInboundMessage>(message) ?? new CollectionInboundMessage("queue-merchant", "queue-operation");
        var command = new InitiateCollectionCommand(
            CollectionId: Guid.NewGuid().ToString("N"),
            MerchantId: payload.MerchantId,
            Amount: 1000m,
            Currency: "NGN",
            CustomerReference: "queue-customer",
            PaymentPurposeCode: "QUEUE",
            RemittanceReference: payload.Operation,
            IdempotencyKey: Guid.NewGuid().ToString("N"),
            ConsentId: "queue-consent",
            DebtorAccountNumber: "0123456789",
            DebtorBankCode: "999",
            CreditorAccountNumber: "1234567890",
            CreditorBankCode: "011",
            CorrelationId: Guid.NewGuid().ToString("N"),
            CausationId: Guid.NewGuid().ToString("N"));
        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(CollectionOrchestrators.CollectionInitiationOrchestrator),
            command,
            cancellation: context.CancellationToken);
    }

    [Function("CollectionsRailsOutboundListener")]
    public async Task ProcessRailsOutboundAsync(
        [ServiceBusTrigger("rails-outbound", Connection = "ServiceBusConnection")]
        string message,
        [DurableClient] DurableTaskClient durableClient,
        FunctionContext context)
    {
        _logger.LogInformation("Received rails-outbound callback for collections workflow.");
        await durableClient.ScheduleNewOrchestrationInstanceAsync(
            nameof(CollectionOrchestrators.CollectionRailCallbackOrchestrator),
            message,
            cancellation: context.CancellationToken);

        await _publisher.PublishAsync(
            "collections-outbound",
            new { CallbackMessage = message },
            new QueueMessageContext(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), "collections.callback.received", "v1"),
            context.CancellationToken);
    }

    private sealed record CollectionInboundMessage(string MerchantId, string Operation);
}
