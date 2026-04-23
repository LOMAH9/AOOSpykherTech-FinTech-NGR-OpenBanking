using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Functions.Orchestrators;

public sealed class MerchantsOrchestrators
{
    [Function(nameof(MerchantOnboardingOrchestrator))]
    public async Task<MerchantOnboardingWorkflowResult> MerchantOnboardingOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var command = context.GetInput<StartMerchantOnboardingCommand>()
            ?? throw new InvalidOperationException("Missing onboarding input.");

        await context.CallActivityAsync<MerchantOnboardingStartedResult>(
            nameof(Activities.MerchantsActivities.StartMerchantOnboardingActivity),
            command);

        await context.CallActivityAsync<Domain.MerchantKycAssessment>(
            nameof(Activities.MerchantsActivities.ExecuteMerchantKycActivity),
            new ExecuteMerchantKycCommand(command.OnboardingId, command.CorrelationId, command.CausationId));

        await context.CallActivityAsync<Domain.MerchantDueDiligenceAssessment>(
            nameof(Activities.MerchantsActivities.ExecuteMerchantDueDiligenceActivity),
            new ExecuteMerchantDueDiligenceCommand(command.OnboardingId, command.CorrelationId, command.CausationId));

        await context.CallActivityAsync<Domain.MerchantVerificationAssessment>(
            nameof(Activities.MerchantsActivities.ExecuteMerchantVerificationActivity),
            new ExecuteMerchantVerificationCommand(command.OnboardingId, command.CorrelationId, command.CausationId));

        return await context.CallActivityAsync<MerchantOnboardingWorkflowResult>(
            nameof(Activities.MerchantsActivities.FinalizeMerchantOnboardingActivity),
            new FinalizeMerchantOnboardingCommand(command.OnboardingId, command.CorrelationId, command.CausationId));
    }
}
