using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPayoutsApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(PayoutsWorkflowCommand).Assembly));
        return services;
    }
}
