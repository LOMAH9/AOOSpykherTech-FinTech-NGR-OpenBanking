using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Azure.Core;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;

public sealed record QueueMessageContext(
    string CorrelationId,
    string CausationId,
    string IdempotencyKey,
    string MessageType,
    string Version);

public interface IQueueMessagePublisher
{
    Task PublishAsync<T>(string queueName, T payload, QueueMessageContext context, CancellationToken cancellationToken);
}

public sealed class ServiceBusQueueMessagePublisher : IQueueMessagePublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client;

    public ServiceBusQueueMessagePublisher(ServiceBusClient client)
    {
        _client = client;
    }

    public async Task PublishAsync<T>(string queueName, T payload, QueueMessageContext context, CancellationToken cancellationToken)
    {
        var sender = _client.CreateSender(queueName);
        var body = JsonSerializer.Serialize(payload);
        var message = new ServiceBusMessage(body)
        {
            MessageId = Guid.NewGuid().ToString("N"),
            CorrelationId = context.CorrelationId,
            Subject = context.MessageType,
            ContentType = "application/json",
        };

        message.ApplicationProperties["x-causation-id"] = context.CausationId;
        message.ApplicationProperties["x-idempotency-key"] = context.IdempotencyKey;
        message.ApplicationProperties["x-version"] = context.Version;

        await sender.SendMessageAsync(message, cancellationToken);
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}

public sealed class NoopQueueMessagePublisher : IQueueMessagePublisher
{
    public Task PublishAsync<T>(string queueName, T payload, QueueMessageContext context, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}

public static class ServiceBusClientFactory
{
    public static ServiceBusClient? Create(ServiceBusPlatformOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ConnectionString))
        {
            return new ServiceBusClient(options.ConnectionString);
        }

        if (!string.IsNullOrWhiteSpace(options.FullyQualifiedNamespace))
        {
            TokenCredential credential = new DefaultAzureCredential();
            return new ServiceBusClient(options.FullyQualifiedNamespace, credential);
        }

        return null;
    }
}
