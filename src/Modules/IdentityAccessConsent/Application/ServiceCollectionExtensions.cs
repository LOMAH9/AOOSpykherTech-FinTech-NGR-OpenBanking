using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Consents;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityAccessConsentApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(IssueConsentCommand).Assembly));
        services.AddValidatorsFromAssembly(typeof(ServiceCollectionExtensions).Assembly);

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(CorrelationBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(IdempotencyBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));

        services.AddSingleton<ISystemClock, SystemClock>();
        services.AddSingleton<ICorrelationContextAccessor, DefaultCorrelationContextAccessor>();

        return services;
    }
}
