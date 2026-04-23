using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCashflowAnalyticsIntelInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<ICashflowAnalyticsIntelOutboundDispatcher, CashflowAnalyticsIntelOutboundDispatcher>();
        return services;
    }
}

internal sealed class CashflowAnalyticsIntelOutboundDispatcher : ICashflowAnalyticsIntelOutboundDispatcher
{
    private readonly IQueueMessagePublisher _publisher;

    public CashflowAnalyticsIntelOutboundDispatcher(IQueueMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchAsync(CashflowAnalyticsIntelWorkflowCommand command, CancellationToken cancellationToken)
    {
        return _publisher.PublishAsync(
            "cashflow-intel-outbound",
            new
            {
                command.RequestId,
                command.MerchantId,
                command.Operation,
                command.CorrelationId,
                command.CausationId,
                command.IdempotencyKey,
                Api = "cashflow-analytics-intel"
            },
            new QueueMessageContext(command.CorrelationId, command.CausationId, command.IdempotencyKey, "cashflow-intel.workflow.completed", "v1"),
            cancellationToken);
    }
}
