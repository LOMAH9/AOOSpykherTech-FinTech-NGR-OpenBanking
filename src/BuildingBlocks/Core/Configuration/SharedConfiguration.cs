namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Configuration;

using Microsoft.Extensions.Configuration;

public sealed class SharedConfiguration
{
    public const string ValuesSectionName = "Values";

    public required string ApplicationName { get; init; }
    public required string EnvironmentName { get; init; }
    public string AzureWebJobsStorage { get; init; } = string.Empty;
    public string FunctionsWorkerRuntime { get; init; } = string.Empty;
    public string ApplicationInsightsConnectionString { get; init; } = string.Empty;
    public string ServiceBusConnection { get; init; } = string.Empty;
    public string RedisConnectionString { get; init; } = string.Empty;
    public IReadOnlyDictionary<string, string> AppSettings { get; init; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public string? GetValue(string key) => AppSettings.TryGetValue(key, out var value) ? value : null;

    public static SharedConfiguration FromConfiguration(IConfiguration configuration, string applicationName, string environmentName)
    {
        var values = configuration.GetSection(ValuesSectionName)
            .GetChildren()
            .Where(section => !string.IsNullOrWhiteSpace(section.Value))
            .ToDictionary(section => section.Key, section => section.Value!, StringComparer.OrdinalIgnoreCase);

        return new SharedConfiguration
        {
            ApplicationName = applicationName,
            EnvironmentName = environmentName,
            AzureWebJobsStorage = ResolveSetting(configuration, values, "AzureWebJobsStorage"),
            FunctionsWorkerRuntime = ResolveSetting(configuration, values, "FUNCTIONS_WORKER_RUNTIME"),
            ApplicationInsightsConnectionString = ResolveSetting(configuration, values, "APPLICATIONINSIGHTS_CONNECTION_STRING"),
            ServiceBusConnection = ResolveSetting(configuration, values, "ServiceBusConnection"),
            RedisConnectionString = ResolveSetting(configuration, values, "Redis__ConnectionString"),
            AppSettings = values
        };
    }

    private static string ResolveSetting(
        IConfiguration configuration,
        IReadOnlyDictionary<string, string> values,
        string key)
    {
        if (values.TryGetValue(key, out var fromValues) && !string.IsNullOrWhiteSpace(fromValues))
        {
            return fromValues;
        }

        return configuration[key] ?? string.Empty;
    }
}
