using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class IdentityAuthenticationActivities
{
    private readonly IMediator _mediator;

    public IdentityAuthenticationActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(RegisterIdentityUserActivity))]
    public Task<RegisterIdentityUserResult> RegisterIdentityUserActivity(
        [ActivityTrigger] RegisterIdentityUserCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(StartTotpEnrollmentActivity))]
    public Task<StartTotpEnrollmentResult> StartTotpEnrollmentActivity(
        [ActivityTrigger] StartTotpEnrollmentCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(ActivateTotpEnrollmentActivity))]
    public Task<ActivateTotpEnrollmentResult> ActivateTotpEnrollmentActivity(
        [ActivityTrigger] ActivateTotpEnrollmentCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(RotateRecoveryCodesActivity))]
    public Task<RotateRecoveryCodesResult> RotateRecoveryCodesActivity(
        [ActivityTrigger] RotateRecoveryCodesCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(InitiateAuthenticationChallengeActivity))]
    public Task<AuthenticationChallengeResult> InitiateAuthenticationChallengeActivity(
        [ActivityTrigger] InitiateAuthenticationChallengeCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(InitiateStepUpAuthenticationChallengeActivity))]
    public Task<AuthenticationChallengeResult> InitiateStepUpAuthenticationChallengeActivity(
        [ActivityTrigger] InitiateStepUpAuthenticationChallengeCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(CompleteAuthenticationChallengeActivity))]
    public Task<AuthenticationCompletionResult> CompleteAuthenticationChallengeActivity(
        [ActivityTrigger] CompleteAuthenticationChallengeCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}
