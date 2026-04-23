# Data and Infrastructure Services (Item 13)

Implemented in `src/Infrastructure/AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform`.

## Implemented Services

- SQL access:
  - `ISqlConnectionFactory`
  - `ISqlSchemaMigrator` (code-first schema creation seam)
- Cosmos access:
  - `ICosmosDocumentStore`
- Blob storage:
  - `IBlobStorageService` (audit and archive writes)
- Table storage:
  - `ITableStorageService` (idempotency/checkpoint entity operations)
- Service Bus:
  - `IQueueMessagePublisher` with metadata context (correlation, causation, idempotency, version)
- Key Vault:
  - `IKeyVaultSecretProvider`
- PGP encryption:
  - `IPgpEncryptionService` (`PgpEncryptionService` using BouncyCastle OpenPGP public/private key workflows)
- Hashing:
  - `IHashingService` (SHA-256)
- Digital signing/verification:
  - `IDigitalSignatureService` (RSA/X.509)
- QR code:
  - `IQrCodeService` (`Net.Codecrete.QrCodeGenerator` with PNG rendering)
- Redis cache:
  - `IRedisCacheService` with explicit TTL support for ephemeral ticket use-cases
- App Insights:
  - `IPlatformTelemetry`
- OpenTelemetry:
  - added via `AddPlatformInfrastructure` tracing hooks
- Downstream REST:
  - `IDownstreamRestClient`
- Downstream SOAP:
  - `IDownstreamSoapClient`
- mTLS certificate handling:
  - `IMtlsCertificateProvider` with key-vault-backed certificate secret retrieval and trust thumbprint checks

## Configuration Sections

- `Sql`
- `Cosmos`
- `BlobStorage`
- `TableStorage`
- `ServiceBus`
- `KeyVault`
- `Redis`
- `mTLS`
- `Downstream`

## Security Notes

- Managed Identity path is used for Service Bus and Key Vault when namespace/vault URIs are provided.
- No secrets are hardcoded in source.
- Queue metadata includes correlation/causation/idempotency fields for replay analysis and traceability.
- mTLS client certificate retrieval is abstracted via Key Vault.
