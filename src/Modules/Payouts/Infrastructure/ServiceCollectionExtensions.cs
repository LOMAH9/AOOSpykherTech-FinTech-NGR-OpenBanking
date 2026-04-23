using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPayoutsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<IPayoutsOutboundDispatcher, PayoutsOutboundDispatcher>();
        return services;
    }
}

internal sealed class PayoutsOutboundDispatcher : IPayoutsOutboundDispatcher
{
    private readonly IQueueMessagePublisher _publisher;

    public PayoutsOutboundDispatcher(IQueueMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchAsync(PayoutsWorkflowCommand command, CancellationToken cancellationToken)
    {
        return _publisher.PublishAsync(
            "payouts-outbound",
            new
            {
                command.RequestId,
                command.MerchantId,
                command.Operation,
                command.CorrelationId,
                command.CausationId,
                command.IdempotencyKey,
                Api = "payouts-disbursements"
            },
            new QueueMessageContext(command.CorrelationId, command.CausationId, command.IdempotencyKey, "payouts.workflow.completed", "v1"),
            cancellationToken);
    }
}
