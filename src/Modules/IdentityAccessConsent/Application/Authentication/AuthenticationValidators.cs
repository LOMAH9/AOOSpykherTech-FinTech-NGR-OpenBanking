using FluentValidation;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

public sealed class RegisterIdentityUserCommandValidator : AbstractValidator<RegisterIdentityUserCommand>
{
    public RegisterIdentityUserCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Username).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Password).NotEmpty().MinimumLength(12);
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public sealed class StartTotpEnrollmentCommandValidator : AbstractValidator<StartTotpEnrollmentCommand>
{
    public StartTotpEnrollmentCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public sealed class ActivateTotpEnrollmentCommandValidator : AbstractValidator<ActivateTotpEnrollmentCommand>
{
    public ActivateTotpEnrollmentCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.EnrollmentId).NotEmpty();
        RuleFor(x => x.VerificationCode).NotEmpty().Length(6);
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public sealed class RotateRecoveryCodesCommandValidator : AbstractValidator<RotateRecoveryCodesCommand>
{
    public RotateRecoveryCodesCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Count).InclusiveBetween(0, 20);
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public sealed class InitiateAuthenticationChallengeCommandValidator : AbstractValidator<InitiateAuthenticationChallengeCommand>
{
    public InitiateAuthenticationChallengeCommandValidator()
    {
        RuleFor(x => x.Username).NotEmpty();
        RuleFor(x => x.Password).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public sealed class InitiateStepUpAuthenticationChallengeCommandValidator : AbstractValidator<InitiateStepUpAuthenticationChallengeCommand>
{
    public InitiateStepUpAuthenticationChallengeCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}

public sealed class CompleteAuthenticationChallengeCommandValidator : AbstractValidator<CompleteAuthenticationChallengeCommand>
{
    public CompleteAuthenticationChallengeCommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.ChallengeId).NotEmpty();
        RuleFor(x => x.VerificationCode).NotEmpty();
        RuleFor(x => x.CorrelationId).NotEmpty();
        RuleFor(x => x.CausationId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty();
    }
}
