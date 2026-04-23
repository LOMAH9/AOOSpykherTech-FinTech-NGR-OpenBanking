namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;

public sealed class ConsentRecord
{
    private ConsentRecord(
        string consentId,
        string merchantId,
        string partnerId,
        string scope,
        DateTimeOffset issuedAtUtc,
        DateTimeOffset expiresAtUtc,
        string status)
    {
        ConsentId = consentId;
        MerchantId = merchantId;
        PartnerId = partnerId;
        Scope = scope;
        IssuedAtUtc = issuedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        Status = status;
    }

    public string ConsentId { get; }
    public string MerchantId { get; }
    public string PartnerId { get; }
    public string Scope { get; }
    public DateTimeOffset IssuedAtUtc { get; }
    public DateTimeOffset ExpiresAtUtc { get; private set; }
    public string Status { get; private set; }

    public static ConsentRecord Issue(string consentId, string merchantId, string partnerId, string scope, DateTimeOffset issuedAtUtc, DateTimeOffset expiresAtUtc)
    {
        return new ConsentRecord(consentId, merchantId, partnerId, scope, issuedAtUtc, expiresAtUtc, "Active");
    }

    public void Revoke()
    {
        Status = "Revoked";
    }

    public void Renew(DateTimeOffset newExpiry)
    {
        ExpiresAtUtc = newExpiry;
        Status = "Active";
    }
}

public interface IConsentRepository
{
    Task AddAsync(ConsentRecord consent, CancellationToken cancellationToken);
    Task<ConsentRecord?> GetAsync(string consentId, CancellationToken cancellationToken);
    Task UpdateAsync(ConsentRecord consent, CancellationToken cancellationToken);
}

public interface ITokenValidator
{
    Task<TokenValidationResult> ValidateAsync(string token, CancellationToken cancellationToken);
}

public interface IMtlsTrustStore
{
    Task<bool> IsTrustedClientCertificateAsync(string thumbprint, CancellationToken cancellationToken);
}

public sealed record TokenValidationResult(
    bool IsValid,
    string? Subject,
    string? ObjectId,
    string? TenantId,
    string? Issuer,
    string? IdentityProvider,
    IReadOnlyCollection<string> Scopes,
    IReadOnlyCollection<string> Roles,
    string? FailureReason);
