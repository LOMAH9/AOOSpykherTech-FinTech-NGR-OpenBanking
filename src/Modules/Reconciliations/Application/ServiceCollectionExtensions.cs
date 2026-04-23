using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddReconciliationsApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ReconciliationsWorkflowCommand).Assembly));
        return services;
    }
}
