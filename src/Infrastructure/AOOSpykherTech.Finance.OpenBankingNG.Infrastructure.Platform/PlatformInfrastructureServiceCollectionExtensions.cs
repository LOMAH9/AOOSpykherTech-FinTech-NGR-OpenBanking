using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Data;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Messaging;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Notifications;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Security;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Storage;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Telemetry;
using Azure.Storage.Blobs;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;

public static class PlatformInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddPlatformInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<SqlOptions>().Bind(configuration.GetSection("Sql")).ValidateDataAnnotations();
        services
            .AddOptions<CosmosOptions>().Bind(configuration.GetSection("Cosmos")).ValidateDataAnnotations();
        services
            .AddOptions<BlobStorageOptions>().Bind(configuration.GetSection("BlobStorage")).ValidateDataAnnotations();
        services
            .AddOptions<TableStorageOptions>().Bind(configuration.GetSection("TableStorage")).ValidateDataAnnotations();
        services
            .AddOptions<ServiceBusPlatformOptions>().Bind(configuration.GetSection("ServiceBus"));
        services
            .AddOptions<KeyVaultOptions>().Bind(configuration.GetSection("KeyVault")).ValidateDataAnnotations();
        services
            .AddOptions<RedisOptions>().Bind(configuration.GetSection("Redis")).ValidateDataAnnotations();
        services
            .AddOptions<MtlsOptions>().Bind(configuration.GetSection("mTLS"));
        services
            .AddOptions<NotificationOptions>().Bind(configuration.GetSection("Notifications"));

        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<ISqlSchemaMigrator, SqlSchemaMigrator>();

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<CosmosOptions>>().Value;
            return new CosmosClient(options.ConnectionString);
        });
        services.AddSingleton<ICosmosDocumentStore, CosmosDocumentStore>();

        services.AddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<BlobStorageOptions>>().Value;
            return new BlobServiceClient(options.ConnectionString);
        });

        services.AddSingleton<IBlobStorageService, BlobStorageService>();
        services.AddSingleton<ITableStorageService, TableStorageService>();

        services.AddSingleton<IKeyVaultSecretProvider, KeyVaultSecretProvider>();

        services.AddSingleton<IPgpEncryptionService, PgpEncryptionService>();
        services.AddSingleton<IHashingService, Sha256HashingService>();
        services.AddSingleton<IDigitalSignatureService, RsaDigitalSignatureService>();
        services.AddSingleton<IQrCodeService, QrCodeService>();
        services.AddSingleton<IMtlsCertificateProvider, MtlsCertificateProvider>();

        services.AddHttpClient(SendGridEmailNotificationService.HttpClientName, client =>
        {
            client.BaseAddress = new Uri("https://api.sendgrid.com/v3/");
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddHttpClient(AzureCommunicationServicesSmsNotificationService.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        services.AddSingleton<IEmailNotificationService>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<NotificationOptions>>().Value;
            return string.Equals(options.Email.Provider, "SendGrid", StringComparison.OrdinalIgnoreCase)
                ? ActivatorUtilities.CreateInstance<SendGridEmailNotificationService>(sp)
                : ActivatorUtilities.CreateInstance<NoopEmailNotificationService>(sp);
        });
        services.AddSingleton<ISmsNotificationService>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<NotificationOptions>>().Value;
            return string.Equals(options.Sms.Provider, "AzureCommunicationServices", StringComparison.OrdinalIgnoreCase)
                ? ActivatorUtilities.CreateInstance<AzureCommunicationServicesSmsNotificationService>(sp)
                : ActivatorUtilities.CreateInstance<NoopSmsNotificationService>(sp);
        });

        services.AddSingleton<IRedisCacheService, RedisCacheService>();

        services.AddApplicationInsightsTelemetryWorkerService();
        services.AddSingleton<IPlatformTelemetry, PlatformTelemetry>();

        services.AddOpenTelemetry()
            .WithTracing(builder =>
            {
                builder
                    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("openbanking-platform"))
                    .AddHttpClientInstrumentation();
            });

        services.AddSingleton<IQueueMessagePublisher>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<ServiceBusPlatformOptions>>().Value;
            var client = ServiceBusClientFactory.Create(options);
            return client is null ? new NoopQueueMessagePublisher() : new ServiceBusQueueMessagePublisher(client);
        });

        return services;
    }
}
