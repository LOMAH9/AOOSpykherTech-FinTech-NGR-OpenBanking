using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class IdentityAuthenticationOrchestrators
{
    [Function(nameof(RegisterIdentityUserOrchestrator))]
    public Task<RegisterIdentityUserResult> RegisterIdentityUserOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<RegisterIdentityUserCommand>()
            ?? throw new InvalidOperationException("Missing identity user registration payload.");
        return context.CallActivityAsync<RegisterIdentityUserResult>(nameof(IdentityAuthenticationActivities.RegisterIdentityUserActivity), input);
    }

    [Function(nameof(StartTotpEnrollmentOrchestrator))]
    public Task<StartTotpEnrollmentResult> StartTotpEnrollmentOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<StartTotpEnrollmentCommand>()
            ?? throw new InvalidOperationException("Missing TOTP enrollment payload.");
        return context.CallActivityAsync<StartTotpEnrollmentResult>(nameof(IdentityAuthenticationActivities.StartTotpEnrollmentActivity), input);
    }

    [Function(nameof(ActivateTotpEnrollmentOrchestrator))]
    public Task<ActivateTotpEnrollmentResult> ActivateTotpEnrollmentOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<ActivateTotpEnrollmentCommand>()
            ?? throw new InvalidOperationException("Missing TOTP activation payload.");
        return context.CallActivityAsync<ActivateTotpEnrollmentResult>(nameof(IdentityAuthenticationActivities.ActivateTotpEnrollmentActivity), input);
    }

    [Function(nameof(RotateRecoveryCodesOrchestrator))]
    public Task<RotateRecoveryCodesResult> RotateRecoveryCodesOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<RotateRecoveryCodesCommand>()
            ?? throw new InvalidOperationException("Missing recovery code rotation payload.");
        return context.CallActivityAsync<RotateRecoveryCodesResult>(nameof(IdentityAuthenticationActivities.RotateRecoveryCodesActivity), input);
    }

    [Function(nameof(InitiateAuthenticationChallengeOrchestrator))]
    public Task<AuthenticationChallengeResult> InitiateAuthenticationChallengeOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<InitiateAuthenticationChallengeCommand>()
            ?? throw new InvalidOperationException("Missing authentication challenge payload.");
        return context.CallActivityAsync<AuthenticationChallengeResult>(nameof(IdentityAuthenticationActivities.InitiateAuthenticationChallengeActivity), input);
    }

    [Function(nameof(InitiateStepUpAuthenticationChallengeOrchestrator))]
    public Task<AuthenticationChallengeResult> InitiateStepUpAuthenticationChallengeOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<InitiateStepUpAuthenticationChallengeCommand>()
            ?? throw new InvalidOperationException("Missing step-up challenge payload.");
        return context.CallActivityAsync<AuthenticationChallengeResult>(nameof(IdentityAuthenticationActivities.InitiateStepUpAuthenticationChallengeActivity), input);
    }

    [Function(nameof(CompleteAuthenticationChallengeOrchestrator))]
    public Task<AuthenticationCompletionResult> CompleteAuthenticationChallengeOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<CompleteAuthenticationChallengeCommand>()
            ?? throw new InvalidOperationException("Missing authentication challenge verification payload.");
        return context.CallActivityAsync<AuthenticationCompletionResult>(nameof(IdentityAuthenticationActivities.CompleteAuthenticationChallengeActivity), input);
    }
}
