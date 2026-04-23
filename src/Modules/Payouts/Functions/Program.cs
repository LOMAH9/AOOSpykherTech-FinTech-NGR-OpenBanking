using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Payouts.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddPayoutsApplication();
        services.AddPayoutsInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
