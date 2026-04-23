using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddConsentsAndPartnersApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(ConsentsAndPartnersWorkflowCommand).Assembly));
        return services;
    }
}
