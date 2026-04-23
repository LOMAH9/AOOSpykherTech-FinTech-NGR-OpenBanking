using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Application.Configuration;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddRailsApplication();
        services.AddRailsInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
