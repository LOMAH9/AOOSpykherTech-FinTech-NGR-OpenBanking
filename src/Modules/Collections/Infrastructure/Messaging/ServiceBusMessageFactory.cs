using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Messaging;
using Azure.Messaging.ServiceBus;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Messaging;

public static class ServiceBusMessageFactory
{
    public static ServiceBusMessage Create<TPayload>(MessageEnvelope<TPayload> envelope)
    {
        var json = JsonSerializer.Serialize(envelope);
        var message = new ServiceBusMessage(json)
        {
            MessageId = envelope.MessageId,
            CorrelationId = envelope.CorrelationId,
            ContentType = "application/json",
            Subject = envelope.MessageType,
        };

        message.ApplicationProperties["x-causation-id"] = envelope.CausationId;
        message.ApplicationProperties["x-idempotency-key"] = envelope.IdempotencyKey;
        message.ApplicationProperties["x-message-version"] = envelope.Version;

        return message;
    }
}
