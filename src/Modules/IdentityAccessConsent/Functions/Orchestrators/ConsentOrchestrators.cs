using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Consents;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class ConsentOrchestrators
{
    [Function(nameof(IssueConsentOrchestrator))]
    public Task<ConsentResult> IssueConsentOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<IssueConsentCommand>() ?? throw new InvalidOperationException("Missing issue consent command");
        return context.CallActivityAsync<ConsentResult>(nameof(ConsentActivities.IssueConsentActivity), input);
    }

    [Function(nameof(RevokeConsentOrchestrator))]
    public Task<ConsentResult> RevokeConsentOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<RevokeConsentCommand>() ?? throw new InvalidOperationException("Missing revoke consent command");
        return context.CallActivityAsync<ConsentResult>(nameof(ConsentActivities.RevokeConsentActivity), input);
    }

    [Function(nameof(RenewConsentOrchestrator))]
    public Task<ConsentResult> RenewConsentOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
    {
        var input = context.GetInput<RenewConsentCommand>() ?? throw new InvalidOperationException("Missing renew consent command");
        return context.CallActivityAsync<ConsentResult>(nameof(ConsentActivities.RenewConsentActivity), input);
    }
}
