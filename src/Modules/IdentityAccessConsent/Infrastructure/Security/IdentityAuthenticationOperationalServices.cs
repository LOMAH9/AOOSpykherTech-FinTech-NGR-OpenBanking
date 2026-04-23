using System.Text;
using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Notifications;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Security;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using Microsoft.Extensions.Logging;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Security;

public sealed class PlatformMfaNotificationService : IMfaNotificationService
{
    private readonly IEmailNotificationService _emailNotificationService;
    private readonly ISmsNotificationService _smsNotificationService;
    private readonly ILogger<PlatformMfaNotificationService> _logger;

    public PlatformMfaNotificationService(
        IEmailNotificationService emailNotificationService,
        ISmsNotificationService smsNotificationService,
        ILogger<PlatformMfaNotificationService> logger)
    {
        _emailNotificationService = emailNotificationService;
        _smsNotificationService = smsNotificationService;
        _logger = logger;
    }

    public async Task SendChallengeCodeAsync(
        IdentityUser user,
        MfaFactorKind factorKind,
        string code,
        string correlationId,
        CancellationToken cancellationToken)
    {
        switch (factorKind)
        {
            case MfaFactorKind.EmailOtp:
            {
                if (string.IsNullOrWhiteSpace(user.EmailAddress))
                {
                    throw new InvalidOperationException("Email OTP factor requested but no email address is registered.");
                }

                var subject = "AOOSpykherTech OpenBankingNG - Verification Code";
                var plainText = $"Your verification code is {code}. This code expires shortly. Do not share it.";
                var html = $"<p>Your verification code is <strong>{code}</strong>.</p><p>This code expires shortly. Do not share it.</p>";

                await _emailNotificationService.SendAsync(
                    new EmailNotificationMessage(user.EmailAddress, subject, plainText, html),
                    correlationId,
                    cancellationToken);
                break;
            }
            case MfaFactorKind.SmsOtp:
            {
                if (string.IsNullOrWhiteSpace(user.PhoneNumber))
                {
                    throw new InvalidOperationException("SMS OTP factor requested but no phone number is registered.");
                }

                var content = $"AOOSpykherTech OpenBankingNG code: {code}. Expires shortly. Do not share.";
                await _smsNotificationService.SendAsync(
                    new SmsNotificationMessage(user.PhoneNumber, content),
                    correlationId,
                    cancellationToken);
                break;
            }
            default:
            {
                _logger.LogDebug(
                    "No out-of-band challenge message required for factor {Factor}. CorrelationId={CorrelationId}; UserId={UserId}",
                    factorKind,
                    correlationId,
                    user.UserId);
                break;
            }
        }

        _logger.LogInformation(
            "MFA challenge dispatched. UserId={UserId}; Factor={Factor}; CorrelationId={CorrelationId}; DestinationHint={DestinationHint}",
            user.UserId,
            factorKind,
            correlationId,
            user.GetMaskedDestination(factorKind));
    }
}

public sealed class StructuredAuthenticationTokenService : IAuthenticationTokenService
{
    public Task<string> IssueAccessTokenAsync(
        IdentityUser user,
        bool mfaSatisfied,
        AuthenticationChallengePurpose purpose,
        string correlationId,
        CancellationToken cancellationToken)
    {
        var payload = new
        {
            sub = user.UserId,
            preferred_username = user.Username,
            amr = mfaSatisfied ? new[] { "pwd", "mfa" } : new[] { "pwd" },
            acr = mfaSatisfied ? "urn:banking:aal2" : "urn:banking:aal1",
            purpose = purpose.ToString(),
            correlationId,
            iat = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            exp = DateTimeOffset.UtcNow.AddMinutes(30).ToUnixTimeSeconds()
        };

        var json = JsonSerializer.Serialize(payload);
        var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
        return Task.FromResult(token);
    }
}

public sealed class StructuredAuthenticationAuditSink : IAuthenticationAuditSink
{
    private readonly ILogger<StructuredAuthenticationAuditSink> _logger;

    public StructuredAuthenticationAuditSink(ILogger<StructuredAuthenticationAuditSink> logger)
    {
        _logger = logger;
    }

    public Task WriteAsync(AuthenticationAuditEntry auditEntry, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "AuthAudit Event={EventType}; Outcome={Outcome}; UserId={UserId}; CorrelationId={CorrelationId}; CausationId={CausationId}; OccurredAtUtc={OccurredAtUtc}; Detail={Detail}",
            auditEntry.EventType,
            auditEntry.Outcome,
            auditEntry.UserId,
            auditEntry.CorrelationId,
            auditEntry.CausationId,
            auditEntry.OccurredAtUtc,
            auditEntry.Detail);

        return Task.CompletedTask;
    }
}

public sealed class QrCodeProvisioningService : IQrCodeProvisioningService
{
    private readonly IQrCodeService _qrCodeService;

    public QrCodeProvisioningService(IQrCodeService qrCodeService)
    {
        _qrCodeService = qrCodeService;
    }

    public string EncodeBase64Png(string payload)
    {
        var pngBytes = _qrCodeService.GeneratePng(payload);
        return Convert.ToBase64String(pngBytes);
    }
}
