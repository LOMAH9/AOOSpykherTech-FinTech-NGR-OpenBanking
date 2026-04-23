using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRiskScoringApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(RiskScoringWorkflowCommand).Assembly));
        return services;
    }
}
