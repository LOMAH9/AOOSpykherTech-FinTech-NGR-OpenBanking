using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddConsentsAndPartnersInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<IConsentsAndPartnersOutboundDispatcher, ConsentsAndPartnersOutboundDispatcher>();
        return services;
    }
}

internal sealed class ConsentsAndPartnersOutboundDispatcher : IConsentsAndPartnersOutboundDispatcher
{
    private readonly IQueueMessagePublisher _publisher;

    public ConsentsAndPartnersOutboundDispatcher(IQueueMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchAsync(ConsentsAndPartnersWorkflowCommand command, CancellationToken cancellationToken)
    {
        return _publisher.PublishAsync(
            "consents-partners-outbound",
            new
            {
                command.RequestId,
                command.MerchantId,
                command.Operation,
                command.CorrelationId,
                command.CausationId,
                command.IdempotencyKey,
                Api = "consents-partners-management"
            },
            new QueueMessageContext(command.CorrelationId, command.CausationId, command.IdempotencyKey, "consents-partners.workflow.completed", "v1"),
            cancellationToken);
    }
}
