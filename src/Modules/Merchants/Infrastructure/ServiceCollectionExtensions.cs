using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure.Compliance;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddMerchantsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<IMerchantOnboardingRepository, InMemoryMerchantOnboardingRepository>();
        services.AddSingleton<IMerchantKycService, NigerianMerchantKycService>();
        services.AddSingleton<IMerchantDueDiligenceService, NigerianMerchantDueDiligenceService>();
        services.AddSingleton<IMerchantVerificationService, NigerianMerchantVerificationService>();
        services.AddSingleton<IMerchantOnboardingAuditSink, StructuredMerchantOnboardingAuditSink>();
        services.AddSingleton<IMerchantsOutboundDispatcher, MerchantsOutboundDispatcher>();
        services.AddSingleton<IIdempotencyStore, InMemoryMerchantIdempotencyStore>();
        services.AddSingleton<IRequestAuthorizer, MerchantRequestAuthorizer>();
        return services;
    }
}

internal sealed class MerchantsOutboundDispatcher : IMerchantsOutboundDispatcher
{
    private readonly IQueueMessagePublisher _publisher;

    public MerchantsOutboundDispatcher(IQueueMessagePublisher publisher)
    {
        _publisher = publisher;
    }

    public Task DispatchOnboardingOutcomeAsync(MerchantOnboardingWorkflowResult result, CancellationToken cancellationToken)
    {
        return _publisher.PublishAsync(
            "merchants/outbound",
            new
            {
                result.OnboardingId,
                result.MerchantId,
                result.Status,
                result.Decision,
                result.Reason,
                result.CorrelationId,
                Api = "merchant-management"
            },
            new QueueMessageContext(result.CorrelationId, result.CorrelationId, result.OnboardingId, "merchants.onboarding.completed", "v1"),
            cancellationToken);
    }
}

internal sealed class MerchantRequestAuthorizer : IRequestAuthorizer
{
    public Task EnsureAuthorizedAsync(string policyName, CancellationToken cancellationToken)
    {
        // Policy decisions are expected from APIM + external IdP in production.
        return Task.CompletedTask;
    }
}

internal sealed class StructuredMerchantOnboardingAuditSink : IMerchantOnboardingAuditSink
{
    private readonly ILogger<StructuredMerchantOnboardingAuditSink> _logger;

    public StructuredMerchantOnboardingAuditSink(ILogger<StructuredMerchantOnboardingAuditSink> logger)
    {
        _logger = logger;
    }

    public Task WriteAsync(MerchantOnboardingAuditRecord record, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "MerchantOnboardingAudit OnboardingId={OnboardingId}; MerchantId={MerchantId}; Stage={Stage}; Status={Status}; CorrelationId={CorrelationId}; OccurredAtUtc={OccurredAtUtc}; DetailsHash={DetailsHash}",
            record.OnboardingId,
            record.MerchantId,
            record.Stage,
            record.Status,
            record.CorrelationId,
            record.OccurredAtUtc,
            record.DetailsHash);
        return Task.CompletedTask;
    }
}
