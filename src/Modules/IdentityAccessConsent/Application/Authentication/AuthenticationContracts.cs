using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Application;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

public sealed record RegisterIdentityUserCommand(
    string UserId,
    string Username,
    string Password,
    string? MerchantId,
    string? PartnerId,
    string? EmailAddress,
    string? PhoneNumber,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<RegisterIdentityUserResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "identity.users.register";
}

public sealed record RegisterIdentityUserResult(string UserId, string Username, DateTimeOffset CreatedAtUtc);

public sealed record StartTotpEnrollmentCommand(
    string UserId,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<StartTotpEnrollmentResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "identity.mfa.totp.enroll";
}

public sealed record StartTotpEnrollmentResult(
    string UserId,
    string EnrollmentId,
    string ProvisioningUri,
    string ProvisioningQrCodeBase64,
    DateTimeOffset ExpiresAtUtc);

public sealed record ActivateTotpEnrollmentCommand(
    string UserId,
    string EnrollmentId,
    string VerificationCode,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<ActivateTotpEnrollmentResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "identity.mfa.totp.activate";
}

public sealed record ActivateTotpEnrollmentResult(
    string UserId,
    bool IsMfaEnabled,
    IReadOnlyCollection<string> RecoveryCodes);

public sealed record RotateRecoveryCodesCommand(
    string UserId,
    int Count,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<RotateRecoveryCodesResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "identity.mfa.recovery.rotate";
}

public sealed record RotateRecoveryCodesResult(string UserId, IReadOnlyCollection<string> RecoveryCodes);

public sealed record InitiateAuthenticationChallengeCommand(
    string Username,
    string Password,
    string? PreferredFactor,
    string? DeviceFingerprint,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<AuthenticationChallengeResult>, IIdempotentCommand;

public sealed record InitiateStepUpAuthenticationChallengeCommand(
    string UserId,
    string? PreferredFactor,
    string? DeviceFingerprint,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<AuthenticationChallengeResult>, IIdempotentCommand, IRequireAuthorization
{
    public string PolicyName => "identity.auth.stepup.initiate";
}

public sealed record CompleteAuthenticationChallengeCommand(
    string ChallengeId,
    string UserId,
    string VerificationCode,
    string? DeviceFingerprint,
    bool RememberDevice,
    string CorrelationId,
    string CausationId,
    string IdempotencyKey) : IRequest<AuthenticationCompletionResult>, IIdempotentCommand;

public sealed record AuthenticationChallengeResult(
    string UserId,
    string ChallengeId,
    string Status,
    bool RequiresMfa,
    string? Factor,
    string? DestinationHint,
    DateTimeOffset? ExpiresAtUtc,
    string? AccessToken,
    string? AuthenticationContextClassRef);

public sealed record AuthenticationCompletionResult(
    string UserId,
    string ChallengeId,
    string Status,
    bool IsAuthenticated,
    string? AccessToken,
    string? FailureReason);

public sealed record GetAuthenticationChallengeStatusQuery(string ChallengeId) : IRequest<AuthenticationChallengeStatusResult>;

public sealed record AuthenticationChallengeStatusResult(
    string ChallengeId,
    string UserId,
    string Status,
    string Factor,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int AttemptCount,
    int MaxAttempts,
    string? FailureReason);
