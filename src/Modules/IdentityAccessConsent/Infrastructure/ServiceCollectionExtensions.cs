using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Persistence;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityAccessConsentInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPlatformInfrastructure(configuration);
        services
            .AddOptions<IdentityAuthenticationOptions>()
            .Bind(configuration.GetSection("IdentityAuthentication"))
            .ValidateDataAnnotations();
        services
            .AddOptions<EntraIdentityOptions>()
            .Bind(configuration.GetSection("IdentityProviders:Entra"))
            .ValidateDataAnnotations();

        services.AddSingleton<IConsentRepository, InMemoryConsentRepository>();
        services.AddSingleton<IIdentityUserRepository, InMemoryIdentityUserRepository>();
        services.AddSingleton<IAuthenticationChallengeRepository, InMemoryAuthenticationChallengeRepository>();
        services.AddSingleton<IIdempotencyStore, InMemoryIdentityIdempotencyStore>();
        services.AddSingleton<IValidatedPrincipalAccessor, AsyncLocalValidatedPrincipalAccessor>();

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITotpProvider, TotpProvider>();
        services.AddSingleton<ISecretCipherService, AesSecretCipherService>();
        services.AddSingleton<IOtpCodeGenerator, SecureOtpCodeGenerator>();
        services.AddSingleton<IMfaNotificationService, PlatformMfaNotificationService>();
        services.AddSingleton<IAuthenticationTokenService, StructuredAuthenticationTokenService>();
        services.AddSingleton<IAuthenticationAuditSink, StructuredAuthenticationAuditSink>();
        services.AddSingleton<IQrCodeProvisioningService, QrCodeProvisioningService>();
        services.AddSingleton<AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application.IRequestAuthorizer, EntraPolicyRequestAuthorizer>();

        services.AddSingleton<ITokenValidator, EntraTokenValidator>();
        services.AddSingleton<IMtlsTrustStore, DefaultMtlsTrustStore>();
        return services;
    }
}
