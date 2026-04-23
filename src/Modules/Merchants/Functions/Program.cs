using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddMerchantsApplication();
        services.AddMerchantsInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
