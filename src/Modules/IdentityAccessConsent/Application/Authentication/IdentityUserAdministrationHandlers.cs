using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Time;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using MediatR;
using Microsoft.Extensions.Options;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

public sealed class RegisterIdentityUserCommandHandler : IRequestHandler<RegisterIdentityUserCommand, RegisterIdentityUserResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly ISystemClock _clock;

    public RegisterIdentityUserCommandHandler(
        IIdentityUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IAuthenticationAuditSink auditSink,
        ISystemClock clock)
    {
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _auditSink = auditSink;
        _clock = clock;
    }

    public async Task<RegisterIdentityUserResult> Handle(RegisterIdentityUserCommand request, CancellationToken cancellationToken)
    {
        var existing = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
        if (existing is not null)
        {
            throw new InvalidOperationException("Identity user already exists.");
        }

        var user = IdentityUser.Register(
            request.UserId,
            request.Username,
            _passwordHasher.Hash(request.Password),
            request.MerchantId,
            request.PartnerId,
            request.EmailAddress,
            request.PhoneNumber,
            _clock.UtcNow);

        await _userRepository.AddAsync(user, cancellationToken);

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.user.registered",
                CorrelationId: request.CorrelationId,
                CausationId: request.CausationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: "Identity principal registered."),
            cancellationToken);

        return new RegisterIdentityUserResult(user.UserId, user.Username, user.CreatedAtUtc);
    }
}

public sealed class StartTotpEnrollmentCommandHandler : IRequestHandler<StartTotpEnrollmentCommand, StartTotpEnrollmentResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly ITotpProvider _totpProvider;
    private readonly ISecretCipherService _secretCipherService;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly IQrCodeProvisioningService _qrCodeProvisioningService;
    private readonly ISystemClock _clock;
    private readonly IdentityAuthenticationOptions _options;

    public StartTotpEnrollmentCommandHandler(
        IIdentityUserRepository userRepository,
        ITotpProvider totpProvider,
        ISecretCipherService secretCipherService,
        IAuthenticationAuditSink auditSink,
        IQrCodeProvisioningService qrCodeProvisioningService,
        ISystemClock clock,
        IOptions<IdentityAuthenticationOptions> options)
    {
        _userRepository = userRepository;
        _totpProvider = totpProvider;
        _secretCipherService = secretCipherService;
        _auditSink = auditSink;
        _qrCodeProvisioningService = qrCodeProvisioningService;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<StartTotpEnrollmentResult> Handle(StartTotpEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("Identity user not found.");

        var sharedSecret = _totpProvider.GenerateSharedSecret();
        var enrollmentId = Guid.NewGuid().ToString("N");
        var expiresAtUtc = _clock.UtcNow.AddMinutes(_options.TotpEnrollmentTtlMinutes);

        user.StartTotpEnrollment(
            enrollmentId,
            _secretCipherService.Encrypt(sharedSecret),
            expiresAtUtc,
            _clock.UtcNow);

        await _userRepository.UpdateAsync(user, cancellationToken);

        var provisioningUri = _totpProvider.BuildProvisioningUri(_options.TotpIssuer, user.Username, sharedSecret);
        var qrCodeBase64 = _qrCodeProvisioningService.EncodeBase64Png(provisioningUri);

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.mfa.totp.enrollment.started",
                CorrelationId: request.CorrelationId,
                CausationId: request.CausationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: $"EnrollmentId={enrollmentId}"),
            cancellationToken);

        return new StartTotpEnrollmentResult(user.UserId, enrollmentId, provisioningUri, qrCodeBase64, expiresAtUtc);
    }
}

public sealed class ActivateTotpEnrollmentCommandHandler : IRequestHandler<ActivateTotpEnrollmentCommand, ActivateTotpEnrollmentResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly ITotpProvider _totpProvider;
    private readonly ISecretCipherService _secretCipherService;
    private readonly IOtpCodeGenerator _codeGenerator;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly ISystemClock _clock;
    private readonly IdentityAuthenticationOptions _options;

    public ActivateTotpEnrollmentCommandHandler(
        IIdentityUserRepository userRepository,
        ITotpProvider totpProvider,
        ISecretCipherService secretCipherService,
        IOtpCodeGenerator codeGenerator,
        IAuthenticationAuditSink auditSink,
        ISystemClock clock,
        IOptions<IdentityAuthenticationOptions> options)
    {
        _userRepository = userRepository;
        _totpProvider = totpProvider;
        _secretCipherService = secretCipherService;
        _codeGenerator = codeGenerator;
        _auditSink = auditSink;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<ActivateTotpEnrollmentResult> Handle(ActivateTotpEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("Identity user not found.");

        if (string.IsNullOrWhiteSpace(user.PendingTotpSecretCipherText))
        {
            throw new InvalidOperationException("No pending TOTP enrollment exists.");
        }

        var sharedSecret = _secretCipherService.Decrypt(user.PendingTotpSecretCipherText);
        var isValid = _totpProvider.ValidateCode(
            sharedSecret,
            request.VerificationCode,
            _clock.UtcNow,
            _options.TotpAllowedDriftWindows,
            _options.TotpTimeStepSeconds);

        if (!isValid)
        {
            throw new UnauthorizedAccessException("Invalid TOTP code.");
        }

        user.ActivateTotpEnrollment(request.EnrollmentId, _clock.UtcNow);

        var recoveryCodes = new List<string>(_options.RecoveryCodeCount);
        var recoveryCodeHashes = new List<string>(_options.RecoveryCodeCount);
        for (var index = 0; index < _options.RecoveryCodeCount; index++)
        {
            var plainCode = _codeGenerator.GenerateRecoveryCode(_options.RecoveryCodeLength);
            recoveryCodes.Add(plainCode);
            recoveryCodeHashes.Add(AuthenticationCodeHashing.HashRecoveryCode(user.UserId, plainCode));
        }

        user.ReplaceRecoveryCodeHashes(recoveryCodeHashes, _clock.UtcNow);
        await _userRepository.UpdateAsync(user, cancellationToken);

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.mfa.totp.enrollment.activated",
                CorrelationId: request.CorrelationId,
                CausationId: request.CausationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: $"RecoveryCodes={recoveryCodes.Count}"),
            cancellationToken);

        return new ActivateTotpEnrollmentResult(user.UserId, user.MfaEnabled, recoveryCodes);
    }
}

public sealed class RotateRecoveryCodesCommandHandler : IRequestHandler<RotateRecoveryCodesCommand, RotateRecoveryCodesResult>
{
    private readonly IIdentityUserRepository _userRepository;
    private readonly IOtpCodeGenerator _codeGenerator;
    private readonly IAuthenticationAuditSink _auditSink;
    private readonly ISystemClock _clock;
    private readonly IdentityAuthenticationOptions _options;

    public RotateRecoveryCodesCommandHandler(
        IIdentityUserRepository userRepository,
        IOtpCodeGenerator codeGenerator,
        IAuthenticationAuditSink auditSink,
        ISystemClock clock,
        IOptions<IdentityAuthenticationOptions> options)
    {
        _userRepository = userRepository;
        _codeGenerator = codeGenerator;
        _auditSink = auditSink;
        _clock = clock;
        _options = options.Value;
    }

    public async Task<RotateRecoveryCodesResult> Handle(RotateRecoveryCodesCommand request, CancellationToken cancellationToken)
    {
        var user = await _userRepository.GetByUserIdAsync(request.UserId, cancellationToken)
            ?? throw new InvalidOperationException("Identity user not found.");

        if (!user.MfaEnabled)
        {
            throw new InvalidOperationException("MFA must be enabled before rotating recovery codes.");
        }

        var count = Math.Min(20, request.Count <= 0 ? _options.RecoveryCodeCount : request.Count);
        var recoveryCodes = new List<string>(count);
        var recoveryCodeHashes = new List<string>(count);

        for (var index = 0; index < count; index++)
        {
            var plainCode = _codeGenerator.GenerateRecoveryCode(_options.RecoveryCodeLength);
            recoveryCodes.Add(plainCode);
            recoveryCodeHashes.Add(AuthenticationCodeHashing.HashRecoveryCode(user.UserId, plainCode));
        }

        user.ReplaceRecoveryCodeHashes(recoveryCodeHashes, _clock.UtcNow);
        await _userRepository.UpdateAsync(user, cancellationToken);

        await _auditSink.WriteAsync(
            new AuthenticationAuditEntry(
                EventId: Guid.NewGuid().ToString("N"),
                UserId: user.UserId,
                EventType: "identity.mfa.recovery_codes.rotated",
                CorrelationId: request.CorrelationId,
                CausationId: request.CausationId,
                OccurredAtUtc: _clock.UtcNow,
                Outcome: "success",
                Detail: $"RecoveryCodes={count}"),
            cancellationToken);

        return new RotateRecoveryCodesResult(user.UserId, recoveryCodes);
    }
}
