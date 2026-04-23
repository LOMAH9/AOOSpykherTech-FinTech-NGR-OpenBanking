namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;

public enum MfaFactorKind
{
    Totp = 1,
    SmsOtp = 2,
    EmailOtp = 3,
    BackupCode = 4
}

public enum AuthenticationChallengePurpose
{
    SignIn = 1,
    StepUp = 2
}

public enum AuthenticationChallengeStatus
{
    Pending = 1,
    Succeeded = 2,
    Failed = 3,
    LockedOut = 4,
    Expired = 5
}

public sealed class IdentityUser
{
    private readonly Dictionary<string, bool> _recoveryCodeHashes = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _trustedDeviceHashes = new(StringComparer.OrdinalIgnoreCase);

    private IdentityUser(
        string userId,
        string username,
        string passwordHash,
        string? merchantId,
        string? partnerId,
        string? emailAddress,
        string? phoneNumber,
        DateTimeOffset createdAtUtc)
    {
        UserId = userId;
        Username = username;
        PasswordHash = passwordHash;
        MerchantId = merchantId;
        PartnerId = partnerId;
        EmailAddress = emailAddress;
        PhoneNumber = phoneNumber;
        CreatedAtUtc = createdAtUtc;
    }

    public string UserId { get; }
    public string Username { get; }
    public string PasswordHash { get; private set; }
    public string? MerchantId { get; }
    public string? PartnerId { get; }
    public string? EmailAddress { get; private set; }
    public string? PhoneNumber { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset LastUpdatedAtUtc { get; private set; }
    public DateTimeOffset? LastSuccessfulAuthenticationAtUtc { get; private set; }
    public int FailedAuthenticationAttempts { get; private set; }
    public DateTimeOffset? LockedUntilUtc { get; private set; }
    public bool MfaEnabled { get; private set; }
    public MfaFactorKind PrimaryMfaFactor { get; private set; } = MfaFactorKind.Totp;
    public string? TotpSecretCipherText { get; private set; }
    public DateTimeOffset? TotpEnrolledAtUtc { get; private set; }
    public string? PendingTotpEnrollmentId { get; private set; }
    public string? PendingTotpSecretCipherText { get; private set; }
    public DateTimeOffset? PendingTotpEnrollmentExpiresAtUtc { get; private set; }
    public IReadOnlyDictionary<string, bool> RecoveryCodeHashes => _recoveryCodeHashes;
    public IReadOnlyDictionary<string, DateTimeOffset> TrustedDeviceHashes => _trustedDeviceHashes;

    public static IdentityUser Register(
        string userId,
        string username,
        string passwordHash,
        string? merchantId,
        string? partnerId,
        string? emailAddress,
        string? phoneNumber,
        DateTimeOffset createdAtUtc)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username is required.", nameof(username));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        return new IdentityUser(
            userId.Trim(),
            username.Trim().ToLowerInvariant(),
            passwordHash,
            merchantId?.Trim(),
            partnerId?.Trim(),
            emailAddress?.Trim(),
            phoneNumber?.Trim(),
            createdAtUtc)
        {
            LastUpdatedAtUtc = createdAtUtc
        };
    }

    public bool IsLocked(DateTimeOffset utcNow) => LockedUntilUtc is { } lockout && lockout > utcNow;

    public bool HasAvailableRecoveryCodes() => _recoveryCodeHashes.Any(x => !x.Value);

    public void SetPrimaryCredentials(string passwordHash, DateTimeOffset changedAtUtc)
    {
        PasswordHash = string.IsNullOrWhiteSpace(passwordHash)
            ? throw new ArgumentException("Password hash is required.", nameof(passwordHash))
            : passwordHash;
        LastUpdatedAtUtc = changedAtUtc;
    }

    public void SetContacts(string? emailAddress, string? phoneNumber, DateTimeOffset changedAtUtc)
    {
        EmailAddress = emailAddress?.Trim();
        PhoneNumber = phoneNumber?.Trim();
        LastUpdatedAtUtc = changedAtUtc;
    }

    public void StartTotpEnrollment(string enrollmentId, string encryptedSharedSecret, DateTimeOffset expiresAtUtc, DateTimeOffset startedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(enrollmentId))
        {
            throw new ArgumentException("Enrollment id is required.", nameof(enrollmentId));
        }

        if (string.IsNullOrWhiteSpace(encryptedSharedSecret))
        {
            throw new ArgumentException("Encrypted shared secret is required.", nameof(encryptedSharedSecret));
        }

        PendingTotpEnrollmentId = enrollmentId;
        PendingTotpSecretCipherText = encryptedSharedSecret;
        PendingTotpEnrollmentExpiresAtUtc = expiresAtUtc;
        LastUpdatedAtUtc = startedAtUtc;
    }

    public void ActivateTotpEnrollment(string enrollmentId, DateTimeOffset activatedAtUtc)
    {
        if (PendingTotpEnrollmentId is null
            || PendingTotpSecretCipherText is null
            || PendingTotpEnrollmentExpiresAtUtc is null)
        {
            throw new InvalidOperationException("No pending TOTP enrollment exists.");
        }

        if (!string.Equals(PendingTotpEnrollmentId, enrollmentId, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Enrollment id does not match pending enrollment.");
        }

        if (PendingTotpEnrollmentExpiresAtUtc <= activatedAtUtc)
        {
            throw new InvalidOperationException("Pending TOTP enrollment has expired.");
        }

        TotpSecretCipherText = PendingTotpSecretCipherText;
        TotpEnrolledAtUtc = activatedAtUtc;
        PrimaryMfaFactor = MfaFactorKind.Totp;
        MfaEnabled = true;

        PendingTotpEnrollmentId = null;
        PendingTotpSecretCipherText = null;
        PendingTotpEnrollmentExpiresAtUtc = null;
        LastUpdatedAtUtc = activatedAtUtc;
    }

    public void ReplaceRecoveryCodeHashes(IEnumerable<string> recoveryCodeHashes, DateTimeOffset generatedAtUtc)
    {
        _recoveryCodeHashes.Clear();
        foreach (var recoveryCodeHash in recoveryCodeHashes)
        {
            if (string.IsNullOrWhiteSpace(recoveryCodeHash))
            {
                continue;
            }

            _recoveryCodeHashes[recoveryCodeHash] = false;
        }

        LastUpdatedAtUtc = generatedAtUtc;
    }

    public bool TryConsumeRecoveryCodeHash(string recoveryCodeHash, DateTimeOffset consumedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(recoveryCodeHash))
        {
            return false;
        }

        if (!_recoveryCodeHashes.TryGetValue(recoveryCodeHash, out var isConsumed) || isConsumed)
        {
            return false;
        }

        _recoveryCodeHashes[recoveryCodeHash] = true;
        LastUpdatedAtUtc = consumedAtUtc;
        return true;
    }

    public void TrustDevice(string deviceHash, DateTimeOffset trustExpiresAtUtc, DateTimeOffset trustedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(deviceHash))
        {
            return;
        }

        _trustedDeviceHashes[deviceHash] = trustExpiresAtUtc;
        LastUpdatedAtUtc = trustedAtUtc;
    }

    public bool IsTrustedDevice(string deviceHash, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(deviceHash))
        {
            return false;
        }

        if (!_trustedDeviceHashes.TryGetValue(deviceHash, out var validUntilUtc))
        {
            return false;
        }

        if (validUntilUtc <= utcNow)
        {
            _trustedDeviceHashes.Remove(deviceHash);
            return false;
        }

        return true;
    }

    public void RecordAuthenticationFailure(DateTimeOffset failedAtUtc, int lockoutThreshold, TimeSpan lockoutDuration)
    {
        FailedAuthenticationAttempts++;
        if (FailedAuthenticationAttempts >= lockoutThreshold)
        {
            LockedUntilUtc = failedAtUtc.Add(lockoutDuration);
        }

        LastUpdatedAtUtc = failedAtUtc;
    }

    public void ResetAuthenticationFailures(DateTimeOffset successfulAtUtc)
    {
        FailedAuthenticationAttempts = 0;
        LockedUntilUtc = null;
        LastSuccessfulAuthenticationAtUtc = successfulAtUtc;
        LastUpdatedAtUtc = successfulAtUtc;
    }

    public string? GetMaskedDestination(MfaFactorKind factorKind)
    {
        return factorKind switch
        {
            MfaFactorKind.EmailOtp => MaskEmail(EmailAddress),
            MfaFactorKind.SmsOtp => MaskPhone(PhoneNumber),
            _ => null
        };
    }

    public bool SupportsMfaFactor(MfaFactorKind factorKind)
    {
        return factorKind switch
        {
            MfaFactorKind.Totp => MfaEnabled && !string.IsNullOrWhiteSpace(TotpSecretCipherText),
            MfaFactorKind.EmailOtp => !string.IsNullOrWhiteSpace(EmailAddress),
            MfaFactorKind.SmsOtp => !string.IsNullOrWhiteSpace(PhoneNumber),
            MfaFactorKind.BackupCode => HasAvailableRecoveryCodes(),
            _ => false
        };
    }

    private static string? MaskEmail(string? emailAddress)
    {
        if (string.IsNullOrWhiteSpace(emailAddress))
        {
            return null;
        }

        var atIndex = emailAddress.IndexOf('@');
        if (atIndex <= 1)
        {
            return "***";
        }

        return $"{emailAddress[0]}***{emailAddress[(atIndex - 1)..]}";
    }

    private static string? MaskPhone(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber) || phoneNumber.Length < 4)
        {
            return null;
        }

        var lastFour = phoneNumber[^4..];
        return $"***{lastFour}";
    }
}

public sealed class AuthenticationChallenge
{
    private AuthenticationChallenge(
        string challengeId,
        string userId,
        AuthenticationChallengePurpose purpose,
        MfaFactorKind factorKind,
        string correlationId,
        string causationId,
        string? idempotencyKey,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc,
        int maxAttempts,
        string? otpCodeHash,
        string? destinationHint)
    {
        ChallengeId = challengeId;
        UserId = userId;
        Purpose = purpose;
        FactorKind = factorKind;
        CorrelationId = correlationId;
        CausationId = causationId;
        IdempotencyKey = idempotencyKey;
        CreatedAtUtc = createdAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        MaxAttempts = maxAttempts;
        OtpCodeHash = otpCodeHash;
        DestinationHint = destinationHint;
    }

    public string ChallengeId { get; }
    public string UserId { get; }
    public AuthenticationChallengePurpose Purpose { get; }
    public MfaFactorKind FactorKind { get; }
    public string CorrelationId { get; }
    public string CausationId { get; }
    public string? IdempotencyKey { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public DateTimeOffset ExpiresAtUtc { get; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public AuthenticationChallengeStatus Status { get; private set; } = AuthenticationChallengeStatus.Pending;
    public int AttemptCount { get; private set; }
    public int MaxAttempts { get; }
    public string? OtpCodeHash { get; private set; }
    public string? DestinationHint { get; }
    public string? FailureReason { get; private set; }

    public static AuthenticationChallenge Create(
        string challengeId,
        string userId,
        AuthenticationChallengePurpose purpose,
        MfaFactorKind factorKind,
        string correlationId,
        string causationId,
        string? idempotencyKey,
        DateTimeOffset createdAtUtc,
        DateTimeOffset expiresAtUtc,
        int maxAttempts,
        string? otpCodeHash,
        string? destinationHint)
    {
        if (string.IsNullOrWhiteSpace(challengeId))
        {
            throw new ArgumentException("Challenge id is required.", nameof(challengeId));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        if (string.IsNullOrWhiteSpace(correlationId))
        {
            throw new ArgumentException("Correlation id is required.", nameof(correlationId));
        }

        if (string.IsNullOrWhiteSpace(causationId))
        {
            throw new ArgumentException("Causation id is required.", nameof(causationId));
        }

        return new AuthenticationChallenge(
            challengeId,
            userId,
            purpose,
            factorKind,
            correlationId,
            causationId,
            idempotencyKey,
            createdAtUtc,
            expiresAtUtc,
            maxAttempts,
            otpCodeHash,
            destinationHint);
    }

    public bool IsExpired(DateTimeOffset utcNow) => ExpiresAtUtc <= utcNow;

    public bool IsTerminal => Status is AuthenticationChallengeStatus.Succeeded
        or AuthenticationChallengeStatus.Failed
        or AuthenticationChallengeStatus.LockedOut
        or AuthenticationChallengeStatus.Expired;

    public void MarkSucceeded(DateTimeOffset completedAtUtc)
    {
        if (IsTerminal)
        {
            throw new InvalidOperationException("Challenge is already completed.");
        }

        Status = AuthenticationChallengeStatus.Succeeded;
        CompletedAtUtc = completedAtUtc;
    }

    public void MarkExpired(DateTimeOffset completedAtUtc)
    {
        if (IsTerminal)
        {
            return;
        }

        Status = AuthenticationChallengeStatus.Expired;
        CompletedAtUtc = completedAtUtc;
        FailureReason = "challenge_expired";
    }

    public void MarkAttemptFailed(DateTimeOffset failedAtUtc, string failureReason)
    {
        if (IsTerminal)
        {
            throw new InvalidOperationException("Challenge is already completed.");
        }

        AttemptCount++;
        FailureReason = failureReason;
        if (AttemptCount >= MaxAttempts)
        {
            Status = AuthenticationChallengeStatus.LockedOut;
            CompletedAtUtc = failedAtUtc;
            return;
        }

        Status = AuthenticationChallengeStatus.Pending;
    }
}

public sealed record AuthenticationAuditEntry(
    string EventId,
    string UserId,
    string EventType,
    string CorrelationId,
    string CausationId,
    DateTimeOffset OccurredAtUtc,
    string Outcome,
    string? Detail);

public interface IIdentityUserRepository
{
    Task AddAsync(IdentityUser user, CancellationToken cancellationToken);
    Task<IdentityUser?> GetByUserIdAsync(string userId, CancellationToken cancellationToken);
    Task<IdentityUser?> GetByUsernameAsync(string username, CancellationToken cancellationToken);
    Task UpdateAsync(IdentityUser user, CancellationToken cancellationToken);
}

public interface IAuthenticationChallengeRepository
{
    Task AddAsync(AuthenticationChallenge challenge, CancellationToken cancellationToken);
    Task<AuthenticationChallenge?> GetAsync(string challengeId, CancellationToken cancellationToken);
    Task UpdateAsync(AuthenticationChallenge challenge, CancellationToken cancellationToken);
}

public interface IPasswordHasher
{
    string Hash(string plaintext);
    bool Verify(string plaintext, string hash);
}

public interface ITotpProvider
{
    string GenerateSharedSecret();
    string BuildProvisioningUri(string issuer, string accountName, string sharedSecret);
    bool ValidateCode(string sharedSecret, string code, DateTimeOffset utcNow, int allowedDriftWindows, int timestepSeconds);
}

public interface ISecretCipherService
{
    string Encrypt(string plaintext);
    string Decrypt(string cipherText);
}

public interface IOtpCodeGenerator
{
    string GenerateNumericCode(int digits);
    string GenerateRecoveryCode(int length);
}

public interface IMfaNotificationService
{
    Task SendChallengeCodeAsync(
        IdentityUser user,
        MfaFactorKind factorKind,
        string code,
        string correlationId,
        CancellationToken cancellationToken);
}

public interface IAuthenticationTokenService
{
    Task<string> IssueAccessTokenAsync(
        IdentityUser user,
        bool mfaSatisfied,
        AuthenticationChallengePurpose purpose,
        string correlationId,
        CancellationToken cancellationToken);
}

public interface IAuthenticationAuditSink
{
    Task WriteAsync(AuthenticationAuditEntry auditEntry, CancellationToken cancellationToken);
}

public interface IQrCodeProvisioningService
{
    string EncodeBase64Png(string payload);
}
