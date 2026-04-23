using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.RiskScoring.Infrastructure;
using Microsoft.Extensions.Hosting;

var host = new HostBuilder()
    .ConfigureOpenBankingFunctionApp()
    .ConfigureServices((context, services) =>
    {
        services.AddRiskScoringApplication();
        services.AddRiskScoringInfrastructure(context.Configuration);
    })
    .Build();

await host.RunAsync();
