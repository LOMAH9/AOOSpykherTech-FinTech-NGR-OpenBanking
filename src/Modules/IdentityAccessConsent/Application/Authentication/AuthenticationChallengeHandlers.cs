using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using MediatR;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

public sealed class InitiateAuthenticationChallengeCommandHandler : IRequestHandler<InitiateAuthenticationChallengeCommand, AuthenticationChallengeResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IAuthenticationChallengeRepository _challengeRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IOtpCodeGenerator _otpCodeGenerator;
    private readonly IMfaNotificationService _notificationService;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly ISystemClock _clock;
    private readonly IdentityAuthenticationOptions _options;

    public InitiateAuthenticationChallengeCommandHandler(
        IIdentityUserRepository userRepository,
        IAuthenticationChallengeRepository challengeRepository,
        IPasswordHasher passwordHasher,
        IOtpCodeGenerator otpCodeGenerator,
        IMfaNotificationService notificationService,
        IAuthenticationTokenService tokenService,
        IAuthenticationAuditSink auditSink,
        ISystemClock clock,
        IOptions<IdentityAuthenticationOptions> options)
    {
        _userRepository = userRepository;
        _challengeRepository = challengeRepository;
        _passwordHasher = passwordHasher;
        _otpCodeGenerator = otpCodeGenerator;
        _notificationService = notificationService;
        _tokenService = tokenService;
        _auditSink = auditSink;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<AuthenticationChallengeResult> Handle(InitiateAuthenticationChallengeCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken)
            ?? throw new UnauthorizedAccessException("Invalid credentials.");

        if (user.IsLocked(_clock.UtcNow))
        {
            throw new UnauthorizedAccessException("Account is temporarily locked due to failed attempts.");
        }

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            user.RecordAuthenticationFailure(
                _clock.UtcNow,
                _options.LockoutThreshold,
                TimeSpan.FromMinutes(_options.LockoutDurationMinutes));
            await _userRepository.UpdateAsync(user, cancellationToken);

            await _auditSink.WriteAsync(
                new AuthenticationAuditEntry(
                    EventId: Guid.NewGuid().ToString("N"),
                    UserId: user.UserId,
                    EventType: "identity.auth.login.failed",
                    CorrelationId: request.CorrelationId,
                    CausationId: request.CausationId,
                    OccurredAtUtc: _clock.UtcNow,
                    Outcome: "failure",
                    Detail: "Invalid primary credential."),
                cancellationToken);

            throw new UnauthorizedAccessException("Invalid credentials.");
        }

        return await CreateChallengeOrSuccessAsync(
            user,
            request.PreferredFactor,
            request.DeviceFingerprint,
            request.CorrelationId,
            request.CausationId,
            request.IdempotencyKey,
            AuthenticationChallengePurpose.SignIn,
            cancellationToken);
    }

    private async Task<AuthenticationChallengeResult> CreateChallengeOrSuccessAsync(
        IdentityUser user,
        string? preferredFactor,
        string? deviceFingerprint,
        string correlationId,
        string causationId,
        string idempotencyKey,
        AuthenticationChallengePurpose purpose,
        CancellationToken cancellationToken)
    {
        var trustedDeviceHash = AuthenticationCodeHashing.HashTrustedDevice(user.UserId, deviceFingerprint);
        var canBypassMfa = purpose == AuthenticationChallengePurpose.SignIn
            && !string.IsNullOrWhiteSpace(trustedDeviceHash)
            && user.IsTrustedDevice(trustedDeviceHash, _clock.UtcNow);

        if (!user.MfaEnabled || canBypassMfa)
        {
            user.ResetAuthenticationFailures(_clock.UtcNow);
            await _userRepository.UpdateAsync(user, cancellationToken);

            var bypassToken = await _tokenService.IssueAccessTokenAsync(
                user,
                mfaSatisfied: user.MfaEnabled,
                purpose,
                correlationId,
                cancellationToken);

            await _auditSink.WriteAsync(
                new AuthenticationAuditEntry(
                    EventId: Guid.NewGuid().ToString("N"),
                    UserId: user.UserId,
                    EventType: "identity.auth.login.succeeded",
                    CorrelationId: correlationId,
                    CausationId: causationId,
                    OccurredAtUtc: _clock.UtcNow,
                    Outcome: "success",
                    Detail: canBypassMfa ? "Trusted device bypass applied." : "MFA not yet enabled."),
                cancellationToken);

            return new AuthenticationChallengeResult(
                user.UserId,
                ChallengeId: string.Empty,
                Status: "Succeeded",
                RequiresMfa: false,
                Factor: null,
                DestinationHint: null,
                ExpiresAtUtc: null,
                AccessToken: bypassToken,
                AuthenticationContextClassRef: user.MfaEnabled ? "urn:banking:aal2" : "urn:banking:aal1");
        }

        var selectedFactor = SelectFactor(user, preferredFactor);
        var challengeId = Guid.NewGuid().ToString("N");
        var expiresAtUtc = _clock.UtcNow.AddSeconds(_options.ChallengeTtlSeconds);
        string? plainOtp = null;
        string? otpCodeHash = null;

        if (selectedFactor is MfaFactorKind.EmailOtp or MfaFactorKind.SmsOtp)
        {
            plainOtp = _otpCodeGenerator.GenerateNumericCode(_options.OtpDigits);
            otpCodeHash = AuthenticationCodeHashing.HashOtpCode(user.UserId, challengeId, plainOtp);
        }

        var challenge = AuthenticationChallenge.Create(
            challengeId,
            user.UserId,
            purpose,
            selectedFactor,
            correlationId,
            causationId,
            idempotencyKey,
            _clock.UtcNow,
            expiresAtUtc,
            _options.MaxChallengeAttempts,
            otpCodeHash,
            user.GetMaskedDestination(selectedFactor));

        await _challengeRepository.AddAsync(challenge, cancellationToken);
        user.ResetAuthenticationFailures(_clock.UtcNow);
        await _userRepository.UpdateAsync(user, cancellationToken);

        if (!string.IsNullOrWhiteSpace(plainOtp))
        {
            await _notificationService.SendChallengeCodeAsync(user, selectedFactor, plainOtp, correlationId, cancellationToken);
        }

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.auth.challenge.issued",
                CorrelationId: correlationId,
                CausationId: causationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: $"Factor={selectedFactor}"),
            cancellationToken);

        return new AuthenticationChallengeResult(
            user.UserId,
            challengeId,
            Status: "Pending",
            RequiresMfa: true,
            Factor: selectedFactor.ToString(),
            DestinationHint: challenge.DestinationHint,
            ExpiresAtUtc: challenge.ExpiresAtUtc,
            AccessToken: null,
            AuthenticationContextClassRef: "urn:banking:aal1");
    }

    private static MfaFactorKind SelectFactor(IdentityUser user, string? preferredFactor)
    {
        if (!string.IsNullOrWhiteSpace(preferredFactor)
            && Enum.TryParse<MfaFactorKind>(preferredFactor, ignoreCase: true, out var parsedPreferredFactor)
            && user.SupportsMfaFactor(parsedPreferredFactor))
        {
            return parsedPreferredFactor;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.Totp))
        {
            return MfaFactorKind.Totp;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.SmsOtp))
        {
            return MfaFactorKind.SmsOtp;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.EmailOtp))
        {
            return MfaFactorKind.EmailOtp;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.BackupCode))
        {
            return MfaFactorKind.BackupCode;
        }

        throw new InvalidOperationException("No supported MFA factor is available for this user.");
    }
}

public sealed class InitiateStepUpAuthenticationChallengeCommandHandler : IRequestHandler<InitiateStepUpAuthenticationChallengeCommand, AuthenticationChallengeResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IAuthenticationChallengeRepository _challengeRepository;
    private readonly IOtpCodeGenerator _otpCodeGenerator;
    private readonly IMfaNotificationService _notificationService;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly ISystemClock _clock;
    private readonly IdentityAuthenticationOptions _options;

    public InitiateStepUpAuthenticationChallengeCommandHandler(
        IIdentityUserRepository userRepository,
        IAuthenticationChallengeRepository challengeRepository,
        IOtpCodeGenerator otpCodeGenerator,
        IMfaNotificationService notificationService,
        IAuthenticationAuditSink auditSink,
        ISystemClock clock,
        IOptions<IdentityAuthenticationOptions> options)
    {
        _userRepository = userRepository;
        _challengeRepository = challengeRepository;
        _otpCodeGenerator = otpCodeGenerator;
        _notificationService = notificationService;
        _auditSink = auditSink;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<AuthenticationChallengeResult> Handle(InitiateStepUpAuthenticationChallengeCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("Identity user not found.");

        if (!user.MfaEnabled)
        {
            throw new InvalidOperationException("MFA is not enabled for this user.");
        }

        var selectedFactor = SelectFactor(user, request.PreferredFactor);
        var challengeId = Guid.NewGuid().ToString("N");
        var expiresAtUtc = _clock.UtcNow.AddSeconds(_options.ChallengeTtlSeconds);

        string? plainOtp = null;
        string? otpCodeHash = null;
        if (selectedFactor is MfaFactorKind.EmailOtp or MfaFactorKind.SmsOtp)
        {
            plainOtp = _otpCodeGenerator.GenerateNumericCode(_options.OtpDigits);
            otpCodeHash = AuthenticationCodeHashing.HashOtpCode(user.UserId, challengeId, plainOtp);
        }

        var challenge = AuthenticationChallenge.Create(
            challengeId,
            user.UserId,
            AuthenticationChallengePurpose.StepUp,
            selectedFactor,
            request.CorrelationId,
            request.CausationId,
            request.IdempotencyKey,
            _clock.UtcNow,
            expiresAtUtc,
            _options.MaxChallengeAttempts,
            otpCodeHash,
            user.GetMaskedDestination(selectedFactor));

        await _challengeRepository.AddAsync(challenge, cancellationToken);

        if (!string.IsNullOrWhiteSpace(plainOtp))
        {
            await _notificationService.SendChallengeCodeAsync(user, selectedFactor, plainOtp, request.CorrelationId, cancellationToken);
        }

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.auth.stepup.challenge.issued",
                CorrelationId: request.CorrelationId,
                CausationId: request.CausationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: $"Factor={selectedFactor}"),
            cancellationToken);

        return new AuthenticationChallengeResult(
            user.UserId,
            challengeId,
            Status: "Pending",
            RequiresMfa: true,
            Factor: selectedFactor.ToString(),
            DestinationHint: challenge.DestinationHint,
            ExpiresAtUtc: challenge.ExpiresAtUtc,
            AccessToken: null,
            AuthenticationContextClassRef: "urn:banking:aal2");
    }

    private static MfaFactorKind SelectFactor(IdentityUser user, string? preferredFactor)
    {
        if (!string.IsNullOrWhiteSpace(preferredFactor)
            && Enum.TryParse<MfaFactorKind>(preferredFactor, ignoreCase: true, out var parsedPreferredFactor)
            && user.SupportsMfaFactor(parsedPreferredFactor))
        {
            return parsedPreferredFactor;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.Totp))
        {
            return MfaFactorKind.Totp;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.SmsOtp))
        {
            return MfaFactorKind.SmsOtp;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.EmailOtp))
        {
            return MfaFactorKind.EmailOtp;
        }

        if (user.SupportsMfaFactor(MfaFactorKind.BackupCode))
        {
            return MfaFactorKind.BackupCode;
        }

        throw new InvalidOperationException("No supported MFA factor is available for this user.");
    }
}

public sealed class CompleteAuthenticationChallengeCommandHandler : IRequestHandler<CompleteAuthenticationChallengeCommand, AuthenticationCompletionResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IAuthenticationChallengeRepository _challengeRepository;
    private readonly ITotpProvider _totpProvider;
    private readonly ISecretCipherService _secretCipherService;
    private readonly IAuthenticationTokenService _tokenService;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly ISystemClock _clock;
    private readonly IdentityAuthenticationOptions _options;

    public CompleteAuthenticationChallengeCommandHandler(
        IIdentityUserRepository userRepository,
        IAuthenticationChallengeRepository challengeRepository,
        ITotpProvider totpProvider,
        ISecretCipherService secretCipherService,
        IAuthenticationTokenService tokenService,
        IAuthenticationAuditSink auditSink,
        ISystemClock clock,
        IOptions<IdentityAuthenticationOptions> options)
    {
        _userRepository = userRepository;
        _challengeRepository = challengeRepository;
        _totpProvider = totpProvider;
        _secretCipherService = secretCipherService;
        _tokenService = tokenService;
        _auditSink = auditSink;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<AuthenticationCompletionResult> Handle(CompleteAuthenticationChallengeCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("Identity user not found.");

        var challenge = await _challengeRepository.GetAsync(request.ChallengeId, cancellationToken)
            ?? throw new InvalidOperationException("Authentication challenge not found.");

        if (!string.Equals(challenge.UserId, user.UserId, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Challenge principal mismatch.");
        }

        if (challenge.IsTerminal)
        {
            return new AuthenticationCompletionResult(
                user.UserId,
                challenge.ChallengeId,
                challenge.Status.ToString(),
                IsAuthenticated: false,
                AccessToken: null,
                FailureReason: challenge.FailureReason ?? "challenge_already_completed");
        }

        if (challenge.IsExpired(_clock.UtcNow))
        {
            challenge.MarkExpired(_clock.UtcNow);
            await _challengeRepository.UpdateAsync(challenge, cancellationToken);

            return new AuthenticationCompletionResult(
                user.UserId,
                challenge.ChallengeId,
                challenge.Status.ToString(),
                IsAuthenticated: false,
                AccessToken: null,
                FailureReason: "challenge_expired");
        }

        var verificationSucceeded = VerifyChallengeCode(user, challenge, request.VerificationCode);
        if (!verificationSucceeded)
        {
            challenge.MarkAttemptFailed(_clock.UtcNow, "invalid_verification_code");
            await _challengeRepository.UpdateAsync(challenge, cancellationToken);

            user.RecordAuthenticationFailure(
                _clock.UtcNow,
                _options.LockoutThreshold,
                TimeSpan.FromMinutes(_options.LockoutDurationMinutes));
            await _userRepository.UpdateAsync(user, cancellationToken);

            await _auditSink.WriteAsync(
                new AuthenticationAuditEntry(
                    EventId: Guid.NewGuid().ToString("N"),
                    UserId: user.UserId,
                    EventType: "identity.auth.challenge.failed",
                    CorrelationId: request.CorrelationId,
                    CausationId: request.CausationId,
                    OccurredAtUtc: _clock.UtcNow,
                    Outcome: "failure",
                    Detail: $"ChallengeId={challenge.ChallengeId};Attempt={challenge.AttemptCount};Status={challenge.Status}"),
                cancellationToken);

            return new AuthenticationCompletionResult(
                user.UserId,
                challenge.ChallengeId,
                challenge.Status.ToString(),
                IsAuthenticated: false,
                AccessToken: null,
                FailureReason: challenge.FailureReason ?? "invalid_verification_code");
        }

        challenge.MarkSucceeded(_clock.UtcNow);
        await _challengeRepository.UpdateAsync(challenge, cancellationToken);

        user.ResetAuthenticationFailures(_clock.UtcNow);
        if (request.RememberDevice && !string.IsNullOrWhiteSpace(request.DeviceFingerprint))
        {
            var trustedDeviceHash = AuthenticationCodeHashing.HashTrustedDevice(user.UserId, request.DeviceFingerprint);
            if (!string.IsNullOrWhiteSpace(trustedDeviceHash))
            {
                user.TrustDevice(
                    trustedDeviceHash,
                    _clock.UtcNow.AddDays(_options.TrustedDeviceDays),
                    _clock.UtcNow);
            }
        }

        await _userRepository.UpdateAsync(user, cancellationToken);

        var accessToken = await _tokenService.IssueAccessTokenAsync(
            user,
            mfaSatisfied: true,
            challenge.Purpose,
            request.CorrelationId,
            cancellationToken);

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.auth.challenge.succeeded",
                CorrelationId: request.CorrelationId,
                CausationId: request.CausationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: $"ChallengeId={challenge.ChallengeId};Factor={challenge.FactorKind}"),
            cancellationToken);

        return new AuthenticationCompletionResult(
            user.UserId,
            challenge.ChallengeId,
            challenge.Status.ToString(),
            IsAuthenticated: true,
            AccessToken: accessToken,
            FailureReason: null);
    }

    private bool VerifyChallengeCode(IdentityUser user, AuthenticationChallenge challenge, string verificationCode)
    {
        if (string.IsNullOrWhiteSpace(verificationCode))
        {
            return false;
        }

        switch (challenge.FactorKind)
        {
            case MfaFactorKind.Totp:
            {
                if (string.IsNullOrWhiteSpace(user.TotpSecretCipherText))
                {
                    return false;
                }

                var sharedSecret = _secretCipherService.Decrypt(user.TotpSecretCipherText);
                return _totpProvider.ValidateCode(
                    sharedSecret,
                    verificationCode,
                    _clock.UtcNow,
                    _options.TotpAllowedDriftWindows,
                    _options.TotpTimeStepSeconds);
            }
            case MfaFactorKind.EmailOtp:
            case MfaFactorKind.SmsOtp:
            {
                if (string.IsNullOrWhiteSpace(challenge.OtpCodeHash))
                {
                    return false;
                }

                var computedHash = AuthenticationCodeHashing.HashOtpCode(user.UserId, challenge.ChallengeId, verificationCode);
                return AuthenticationCodeHashing.FixedTimeEquals(computedHash, challenge.OtpCodeHash);
            }
            case MfaFactorKind.BackupCode:
            {
                var backupCodeHash = AuthenticationCodeHashing.HashRecoveryCode(user.UserId, verificationCode);
                return user.TryConsumeRecoveryCodeHash(backupCodeHash, _clock.UtcNow);
            }
            default:
                return false;
        }
    }
}
