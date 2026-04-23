using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCashflowAnalyticsIntelApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(CashflowAnalyticsIntelWorkflowCommand).Assembly));
        return services;
    }
}
