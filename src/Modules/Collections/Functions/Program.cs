using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddCollectionsApplication();
        services.AddCollectionsInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
