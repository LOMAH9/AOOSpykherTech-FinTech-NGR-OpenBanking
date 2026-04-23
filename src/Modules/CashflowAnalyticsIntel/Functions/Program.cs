using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.CashflowAnalyticsIntel.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddCashflowAnalyticsIntelApplication();
        services.AddCashflowAnalyticsIntelInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
