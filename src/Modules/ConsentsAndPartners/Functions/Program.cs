using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.ConsentsAndPartners.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddConsentsAndPartnersApplication();
        services.AddConsentsAndPartnersInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
