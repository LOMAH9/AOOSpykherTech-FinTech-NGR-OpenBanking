using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions.Security;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddIdentityAccessConsentApplication();
        services.AddIdentityAccessConsentInfrastructure(context.Configuration);
        services.AddSingleton<EntraFunctionAuthorizationGuard>();
    })
    .Build();

await host.RunAsync();
