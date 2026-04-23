using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Services;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Messaging;

public sealed class ServiceBusCollectionRailDispatchGateway : ICollectionRailDispatchGateway
{
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusCollectionRailDispatchGateway> _logger;

    public ServiceBusCollectionRailDispatchGateway(
        ServiceBusClient serviceBusClient,
        ILogger<ServiceBusCollectionRailDispatchGateway> logger)
    {
        _sender = serviceBusClient.CreateSender("rails-inbound");
        _logger = logger;
    }

    public async Task DispatchToRailsAsync(
        RailRequest railRequest,
        string correlationId,
        string causationId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var envelope = new MessageEnvelope<RailRequest>(
            MessageId: Guid.NewGuid().ToString("N"),
            MessageType: "rail.request",
            Version: "v1",
            CorrelationId: correlationId,
            CausationId: causationId,
            OccurredAtUtc: DateTimeOffset.UtcNow,
            IdempotencyKey: idempotencyKey,
            Payload: railRequest);

        var message = ServiceBusMessageFactory.Create(envelope);
        await _sender.SendMessageAsync(message, cancellationToken);

        _logger.LogInformation(
            "Published rails request {RequestId} with correlation {CorrelationId}",
            railRequest.RequestId,
            correlationId);
    }
}
