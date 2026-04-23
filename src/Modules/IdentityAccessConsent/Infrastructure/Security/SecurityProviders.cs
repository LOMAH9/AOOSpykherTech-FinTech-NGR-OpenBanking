using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;

public sealed class DefaultTokenValidator : ITokenValidator
{
    public Task<TokenValidationResult> ValidateAsync(string token, CancellationToken cancellationToken)
    {
        var isValid = !string.IsNullOrWhiteSpace(token);
        return Task.FromResult(new TokenValidationResult(
            IsValid: isValid,
            Subject: null,
            ObjectId: null,
            TenantId: null,
            Issuer: null,
            IdentityProvider: isValid ? "Default" : null,
            Scopes: [],
            Roles: [],
            FailureReason: isValid ? null : "bearer_token_missing"));
    }
}

public sealed class DefaultMtlsTrustStore : IMtlsTrustStore
{
    public Task<bool> IsTrustedClientCertificateAsync(string thumbprint, CancellationToken cancellationToken)
    {
        return Task.FromResult(!string.IsNullOrWhiteSpace(thumbprint));
    }
}
