namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Extensions;

using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.FunctionApp.Middleware;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Observability;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Configuration;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Json;
using Serilog.Sinks.ApplicationInsights.TelemetryConverters;

public static class HostBuilderExtensions
{
    public static IHostBuilder ConfigureOpenBankingFunctionApp(this IHostBuilder hostBuilder)
    {
        hostBuilder.ConfigureAppConfiguration((context, configBuilder) =>
        {
            configBuilder
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true, reloadOnChange: true)
                .AddJsonFile("local.settings.json", optional: true, reloadOnChange: true)
                .AddEnvironmentVariables();
        });

        hostBuilder.UseSerilog((context, loggerConfiguration) =>
        {
            loggerConfiguration
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
                .MinimumLevel.Override("System", LogEventLevel.Warning)
                .MinimumLevel.Override("Worker", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", context.HostingEnvironment.ApplicationName)
                .WriteTo.Console(new JsonFormatter(renderMessage: true));

            var appInsightsConnectionString = context.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"];
            if (!string.IsNullOrWhiteSpace(appInsightsConnectionString))
            {
                loggerConfiguration.WriteTo.ApplicationInsights(appInsightsConnectionString, TelemetryConverter.Traces);
            }
        });

        hostBuilder.ConfigureFunctionsWorkerDefaults(workerApp =>
        {
            workerApp.UseMiddleware<CorrelationIdMiddleware>();
            workerApp.UseMiddleware<FunctionInvocationLoggingMiddleware>();
            workerApp.UseMiddleware<ExceptionHandlingMiddleware>();
            workerApp.UseMiddleware<IdempotencyMiddleware>();
        });

        hostBuilder.ConfigureServices((context, services) =>
        {
            var sharedConfiguration = SharedConfiguration.FromConfiguration(
                context.Configuration,
                context.HostingEnvironment.ApplicationName,
                context.HostingEnvironment.EnvironmentName);

            services.TryAddSingleton(sharedConfiguration);
            services.TryAddSingleton<FunctionCorrelationContextAccessor>();
            services.TryAddSingleton<ICorrelationContextAccessor>(sp => sp.GetRequiredService<FunctionCorrelationContextAccessor>());
            services.TryAddSingleton<IIdempotencyStore, NoopIdempotencyStore>();
        });

        return hostBuilder;
    }

    private sealed class NoopIdempotencyStore : IIdempotencyStore
    {
        public Task<bool> HasProcessedAsync(string key, CancellationToken cancellationToken) => Task.FromResult(false);
        public Task MarkProcessedAsync(string key, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
