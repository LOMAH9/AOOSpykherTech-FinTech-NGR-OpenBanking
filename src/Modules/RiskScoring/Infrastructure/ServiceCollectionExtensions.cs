using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRiskScoringInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<IRiskScoringOutboundDispatcher, RiskScoringOutboundDispatcher>();
        return services;
    }
}

internal sealed class RiskScoringOutboundDispatcher : IRiskScoringOutboundDispatcher
{
    private readonly IQueueMessagePublisher _publisher;

    public RiskScoringOutboundDispatcher(IQueueMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchAsync(RiskScoringWorkflowCommand command, CancellationToken cancellationToken)
    {
        return _publisher.PublishAsync(
            "risk-scoring-outbound",
            new
            {
                command.RequestId,
                command.MerchantId,
                command.Operation,
                command.CorrelationId,
                command.CausationId,
                command.IdempotencyKey,
                Api = "risk-scoring"
            },
            new QueueMessageContext(command.CorrelationId, command.CausationId, command.IdempotencyKey, "risk-scoring.workflow.completed", "v1"),
            cancellationToken);
    }
}
