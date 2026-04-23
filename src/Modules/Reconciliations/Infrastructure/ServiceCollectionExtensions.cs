using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReconciliationsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<IReconciliationsOutboundDispatcher, ReconciliationsOutboundDispatcher>();
        return services;
    }
}

internal sealed class ReconciliationsOutboundDispatcher : IReconciliationsOutboundDispatcher
{
    private readonly IQueueMessagePublisher _publisher;

    public ReconciliationsOutboundDispatcher(IQueueMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchAsync(ReconciliationsWorkflowCommand command, CancellationToken cancellationToken)
    {
        return _publisher.PublishAsync(
            "reconciliations-outbound",
            new
            {
                command.RequestId,
                command.MerchantId,
                command.Operation,
                command.CorrelationId,
                command.CausationId,
                command.IdempotencyKey,
                Api = "reconciliations-disputes-exceptions"
            },
            new QueueMessageContext(command.CorrelationId, command.CausationId, command.IdempotencyKey, "reconciliations.workflow.completed", "v1"),
            cancellationToken);
    }
}
