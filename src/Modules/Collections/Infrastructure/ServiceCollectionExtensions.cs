using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application.Services;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Security;
using Azure.Identity;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCollectionsInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services.AddSingleton<ICollectionRepository, InMemoryCollectionRepository>();
        services.AddSingleton<ICollectionAuditSink, LogCollectionAuditSink>();
        services.AddSingleton<IIdempotencyStore, InMemoryIdempotencyStore>();
        services.AddSingleton<IRequestAuthorizer, DefaultRequestAuthorizer>();

        var serviceBusFullyQualifiedNamespace = configuration["ServiceBus:FullyQualifiedNamespace"];
        if (!string.IsNullOrWhiteSpace(serviceBusFullyQualifiedNamespace))
        {
            services.AddSingleton(_ => new ServiceBusClient(serviceBusFullyQualifiedNamespace, new DefaultAzureCredential()));
            services.AddSingleton<ICollectionRailDispatchGateway, ServiceBusCollectionRailDispatchGateway>();
        }
        else
        {
            services.AddSingleton<ICollectionRailDispatchGateway, NoopCollectionRailDispatchGateway>();
        }

        return services;
    }
}

internal sealed class NoopCollectionRailDispatchGateway : ICollectionRailDispatchGateway
{
    public Task DispatchToRailsAsync(
        AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical.RailRequest railRequest,
        string correlationId,
        string causationId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
