using System.ComponentModel.DataAnnotations;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;

public sealed class SqlOptions
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;
}

public sealed class CosmosOptions
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string DatabaseName { get; init; } = "openbanking";
}

public sealed class BlobStorageOptions
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string AuditContainer { get; init; } = "audit-evidence";

    [Required]
    public string ArchiveContainer { get; init; } = "archive-payloads";
}

public sealed class TableStorageOptions
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    public string TableName { get; init; } = "idempotency";
}

public sealed class ServiceBusPlatformOptions
{
    public string? FullyQualifiedNamespace { get; init; }
    public string? ConnectionString { get; init; }
}

public sealed class KeyVaultOptions
{
    [Required]
    public string VaultUri { get; init; } = string.Empty;
}

public sealed class RedisOptions
{
    [Required]
    public string ConnectionString { get; init; } = string.Empty;
}

public sealed class MtlsOptions
{
    public string? ClientCertificateSecretName { get; init; }
    public string? ClientCertificatePasswordSecretName { get; init; }
    public string[] TrustedClientThumbprints { get; init; } = [];
}

public sealed class NotificationOptions
{
    public EmailNotificationOptions Email { get; init; } = new();
    public SmsNotificationOptions Sms { get; init; } = new();
}

public sealed class EmailNotificationOptions
{
    public string Provider { get; init; } = "None";
    public string? FromAddress { get; init; }
    public string? FromDisplayName { get; init; }
    public string? SendGridApiKey { get; init; }
    public string? SendGridApiKeySecretName { get; init; }
}

public sealed class SmsNotificationOptions
{
    public string Provider { get; init; } = "None";
    public string? SenderPhoneNumber { get; init; }
    public string? AzureCommunicationServicesEndpoint { get; init; }
}
