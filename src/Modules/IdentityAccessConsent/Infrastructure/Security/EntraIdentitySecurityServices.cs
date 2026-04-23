using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using DomainTokenValidationResult = AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain.TokenValidationResult;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;

public interface IValidatedPrincipalAccessor
{
    DomainTokenValidationResult? Principal { get; }
    void Set(DomainTokenValidationResult result);
    void Clear();
}

public sealed class AsyncLocalValidatedPrincipalAccessor : IValidatedPrincipalAccessor
{
    private static readonly AsyncLocal<DomainTokenValidationResult?> CurrentPrincipal = new();

    public DomainTokenValidationResult? Principal => CurrentPrincipal.Value;

    public void Set(DomainTokenValidationResult result)
    {
        CurrentPrincipal.Value = result;
    }

    public void Clear()
    {
        CurrentPrincipal.Value = null;
    }
}

public sealed class EntraTokenValidator : ITokenValidator
{
    private readonly EntraIdentityOptions _options;
    private readonly ILogger<EntraTokenValidator> _logger;
    private readonly ConcurrentDictionary<string, IConfigurationManager<OpenIdConnectConfiguration>> _configurationManagers = new(StringComparer.OrdinalIgnoreCase);

    public EntraTokenValidator(IOptions<EntraIdentityOptions> options, ILogger<EntraTokenValidator> logger)
    {
        _options = options.Value;
        _logger = logger;
        JwtSecurityTokenHandler.DefaultMapInboundClaims = false;
    }

    public async Task<DomainTokenValidationResult> ValidateAsync(string token, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return Invalid("bearer_token_missing");
        }

        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(token))
        {
            return Invalid("malformed_token");
        }

        JwtSecurityToken untrustedToken;
        try
        {
            untrustedToken = handler.ReadJwtToken(token);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Unable to parse bearer token.");
            return Invalid("malformed_token");
        }

        var validationCandidates = BuildValidationCandidates(untrustedToken).ToList();
        if (validationCandidates.Count == 0)
        {
            return Invalid("no_identity_provider_configured");
        }

        var failures = new List<string>(validationCandidates.Count);
        foreach (var candidate in validationCandidates)
        {
            try
            {
                var configManager = GetConfigurationManager(candidate.MetadataAddress);
                var openIdConfig = await configManager.GetConfigurationAsync(cancellationToken);

                var parameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuers = candidate.ValidIssuers.Count == 0
                        ? [openIdConfig.Issuer]
                        : candidate.ValidIssuers,
                    ValidateAudience = true,
                    ValidAudiences = candidate.ValidAudiences,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKeys = openIdConfig.SigningKeys,
                    RequireSignedTokens = true,
                    RequireExpirationTime = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(_options.ClockSkewSeconds),
                    NameClaimType = "name",
                    RoleClaimType = "roles"
                };

                var principal = handler.ValidateToken(token, parameters, out _);

                if (candidate.RequiredB2CPolicy is not null && !HasMatchingB2cPolicy(principal, candidate.RequiredB2CPolicy))
                {
                    failures.Add($"{candidate.IdentityProvider}:policy_mismatch");
                    continue;
                }

                return Valid(principal, candidate.IdentityProvider);
            }
            catch (Exception ex) when (ex is SecurityTokenException
                                       or InvalidOperationException
                                       or HttpRequestException
                                       or OpenIdConnectProtocolException)
            {
                _logger.LogWarning(
                    ex,
                    "Entra token validation failed for provider {IdentityProvider}.",
                    candidate.IdentityProvider);

                failures.Add($"{candidate.IdentityProvider}:{ex.GetType().Name}");
            }
        }

        return Invalid(failures.Count == 0 ? "token_validation_failed" : string.Join(';', failures));
    }

    private static bool HasMatchingB2cPolicy(ClaimsPrincipal principal, string expectedPolicy)
    {
        var tfp = principal.FindFirst("tfp")?.Value;
        var acr = principal.FindFirst("acr")?.Value;
        return string.Equals(tfp, expectedPolicy, StringComparison.OrdinalIgnoreCase)
            || string.Equals(acr, expectedPolicy, StringComparison.OrdinalIgnoreCase);
    }

    private IEnumerable<ValidationCandidate> BuildValidationCandidates(JwtSecurityToken untrustedToken)
    {
        if (_options.B2B.Enabled)
        {
            var audiences = BuildAudiences(_options.B2B.ClientId, _options.B2B.AdditionalAudiences);
            if (audiences.Count > 0)
            {
                var metadataAddress = string.IsNullOrWhiteSpace(_options.B2B.MetadataAddress)
                    ? $"https://login.microsoftonline.com/{_options.B2B.TenantId}/v2.0/.well-known/openid-configuration"
                    : _options.B2B.MetadataAddress!;

                var validIssuers = new List<string>();
                if (!string.IsNullOrWhiteSpace(_options.B2B.TenantId))
                {
                    validIssuers.Add($"https://login.microsoftonline.com/{_options.B2B.TenantId}/v2.0");
                    validIssuers.Add($"https://sts.windows.net/{_options.B2B.TenantId}/");
                }

                yield return new ValidationCandidate(
                    IdentityProvider: "Entra-B2B",
                    MetadataAddress: metadataAddress,
                    ValidAudiences: audiences,
                    ValidIssuers: validIssuers,
                    RequiredB2CPolicy: null);
            }
        }

        if (!_options.B2C.Enabled
            || string.IsNullOrWhiteSpace(_options.B2C.AuthorityHost)
            || string.IsNullOrWhiteSpace(_options.B2C.TenantDomain))
        {
            yield break;
        }

        var policies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(_options.B2C.PrimaryPolicy))
        {
            policies.Add(_options.B2C.PrimaryPolicy);
        }

        foreach (var policy in _options.B2C.AdditionalPolicies.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            policies.Add(policy);
        }

        if (policies.Count == 0)
        {
            yield break;
        }

        var untrustedPolicy = untrustedToken.Claims.FirstOrDefault(x =>
            x.Type.Equals("tfp", StringComparison.OrdinalIgnoreCase)
            || x.Type.Equals("acr", StringComparison.OrdinalIgnoreCase))?.Value;

        var selectedPolicies = !string.IsNullOrWhiteSpace(untrustedPolicy) && policies.Contains(untrustedPolicy)
            ? [untrustedPolicy]
            : policies;

        foreach (var policy in selectedPolicies)
        {
            var metadataAddress = $"{_options.B2C.AuthorityHost!.TrimEnd('/')}/{_options.B2C.TenantDomain}/{policy}/v2.0/.well-known/openid-configuration";
            var audiences = BuildAudiences(_options.B2C.ClientId, _options.B2C.AdditionalAudiences);
            if (audiences.Count == 0)
            {
                continue;
            }

            yield return new ValidationCandidate(
                IdentityProvider: "Entra-B2C",
                MetadataAddress: metadataAddress,
                ValidAudiences: audiences,
                ValidIssuers: [],
                RequiredB2CPolicy: policy);
        }
    }

    private IConfigurationManager<OpenIdConnectConfiguration> GetConfigurationManager(string metadataAddress)
    {
        return _configurationManagers.GetOrAdd(metadataAddress, static key =>
        {
            return new ConfigurationManager<OpenIdConnectConfiguration>(
                key,
                new OpenIdConnectConfigurationRetriever(),
                new HttpDocumentRetriever
                {
                    RequireHttps = true
                });
        });
    }

    private static List<string> BuildAudiences(string? clientId, IEnumerable<string> additionalAudiences)
    {
        var audiences = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(clientId))
        {
            audiences.Add(clientId);
            audiences.Add($"api://{clientId}");
        }

        foreach (var audience in additionalAudiences.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            audiences.Add(audience);
        }

        return audiences.ToList();
    }

    private static DomainTokenValidationResult Valid(ClaimsPrincipal principal, string provider)
    {
        var scopeClaim = principal.FindFirst("scp")?.Value ?? string.Empty;
        var scopes = scopeClaim
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var roles = principal.FindAll("roles")
            .Select(x => x.Value)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new DomainTokenValidationResult(
            IsValid: true,
            Subject: principal.FindFirst("sub")?.Value,
            ObjectId: principal.FindFirst("oid")?.Value,
            TenantId: principal.FindFirst("tid")?.Value,
            Issuer: principal.FindFirst("iss")?.Value,
            IdentityProvider: provider,
            Scopes: scopes,
            Roles: roles,
            FailureReason: null);
    }

    private static DomainTokenValidationResult Invalid(string failureReason)
    {
        return new DomainTokenValidationResult(
            IsValid: false,
            Subject: null,
            ObjectId: null,
            TenantId: null,
            Issuer: null,
            IdentityProvider: null,
            Scopes: [],
            Roles: [],
            FailureReason: failureReason);
    }

    private sealed record ValidationCandidate(
        string IdentityProvider,
        string MetadataAddress,
        IReadOnlyCollection<string> ValidAudiences,
        IReadOnlyCollection<string> ValidIssuers,
        string? RequiredB2CPolicy);
}

public sealed class EntraPolicyRequestAuthorizer : IRequestAuthorizer
{
    private static readonly Dictionary<string, string[]> DefaultScopeRequirements = new(StringComparer.OrdinalIgnoreCase)
    {
        ["identity.users.register"] = ["openbanking.identity.users.register"],
        ["identity.mfa.totp.enroll"] = ["openbanking.identity.mfa.enroll"],
        ["identity.mfa.totp.activate"] = ["openbanking.identity.mfa.enroll"],
        ["identity.mfa.recovery.rotate"] = ["openbanking.identity.mfa.recovery.rotate"],
        ["identity.auth.stepup.initiate"] = ["openbanking.identity.auth.stepup"],
        ["identity.consent.issue"] = ["openbanking.identity.consents.write"],
        ["identity.consent.revoke"] = ["openbanking.identity.consents.write"],
        ["identity.consent.renew"] = ["openbanking.identity.consents.write"],
        ["identity.auth.challenge.read"] = ["openbanking.identity.auth.read"],
        ["identity.auth.workflow.read"] = ["openbanking.identity.auth.read"]
    };

    private static readonly Dictionary<string, string[]> DefaultRoleRequirements = new(StringComparer.OrdinalIgnoreCase)
    {
        ["identity.users.register"] = ["OpenBanking.IdentityAdmin", "OpenBanking.SecurityAdmin"],
        ["identity.mfa.recovery.rotate"] = ["OpenBanking.IdentityAdmin", "OpenBanking.SecurityAdmin"],
        ["identity.auth.stepup.initiate"] = ["OpenBanking.IdentityAdmin", "OpenBanking.RiskAnalyst"]
    };

    private readonly IValidatedPrincipalAccessor _principalAccessor;
    private readonly EntraIdentityOptions _options;

    public EntraPolicyRequestAuthorizer(
        IValidatedPrincipalAccessor principalAccessor,
        IOptions<EntraIdentityOptions> options)
    {
        _principalAccessor = principalAccessor;
        _options = options.Value;
    }

    public Task EnsureAuthorizedAsync(string policyName, CancellationToken cancellationToken)
    {
        var principal = _principalAccessor.Principal;
        if (principal is null)
        {
            // Durable activity and queue-triggered execution runs outside direct HTTP principal context.
            return Task.CompletedTask;
        }

        if (!principal.IsValid)
        {
            throw new UnauthorizedAccessException("Bearer token validation failed.");
        }

        var requiredScopes = ResolveRequirements(policyName, _options.PolicyScopeRequirements, DefaultScopeRequirements);
        if (requiredScopes.Count > 0 && !HasIntersection(principal.Scopes, requiredScopes))
        {
            throw new UnauthorizedAccessException($"Missing required scope for policy {policyName}.");
        }

        var requiredRoles = ResolveRequirements(policyName, _options.PolicyRoleRequirements, DefaultRoleRequirements);
        if (requiredRoles.Count > 0 && !HasIntersection(principal.Roles, requiredRoles))
        {
            throw new UnauthorizedAccessException($"Missing required role for policy {policyName}.");
        }

        return Task.CompletedTask;
    }

    private static IReadOnlyCollection<string> ResolveRequirements(
        string policyName,
        IReadOnlyDictionary<string, string[]> configured,
        IReadOnlyDictionary<string, string[]> defaults)
    {
        if (configured.TryGetValue(policyName, out var configuredRequirements))
        {
            return configuredRequirements
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        if (defaults.TryGetValue(policyName, out var defaultRequirements))
        {
            return defaultRequirements;
        }

        return [];
    }

    private static bool HasIntersection(IReadOnlyCollection<string> granted, IReadOnlyCollection<string> required)
    {
        var grantedSet = new HashSet<string>(granted, StringComparer.OrdinalIgnoreCase);
        return required.Any(grantedSet.Contains);
    }
}
