using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Reconciliations.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddReconciliationsApplication();
        services.AddReconciliationsInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
