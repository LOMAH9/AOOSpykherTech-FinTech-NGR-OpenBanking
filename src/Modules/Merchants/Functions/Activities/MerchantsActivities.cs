using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Application;
using MediatR;
using Microsoft.Azure.Functions.Worker;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Functions.Activities;

public sealed class MerchantsActivities
{
    private readonly IMediator _mediator;

    public MerchantsActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(StartMerchantOnboardingActivity))]
    public Task<MerchantOnboardingStartedResult> StartMerchantOnboardingActivity(
        [ActivityTrigger] StartMerchantOnboardingCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(ExecuteMerchantKycActivity))]
    public Task<AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain.MerchantKycAssessment> ExecuteMerchantKycActivity(
        [ActivityTrigger] ExecuteMerchantKycCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(ExecuteMerchantDueDiligenceActivity))]
    public Task<AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain.MerchantDueDiligenceAssessment> ExecuteMerchantDueDiligenceActivity(
        [ActivityTrigger] ExecuteMerchantDueDiligenceCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(ExecuteMerchantVerificationActivity))]
    public Task<AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain.MerchantVerificationAssessment> ExecuteMerchantVerificationActivity(
        [ActivityTrigger] ExecuteMerchantVerificationCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }

    [Function(nameof(FinalizeMerchantOnboardingActivity))]
    public Task<MerchantOnboardingWorkflowResult> FinalizeMerchantOnboardingActivity(
        [ActivityTrigger] FinalizeMerchantOnboardingCommand command,
        FunctionContext context)
    {
        return _mediator.Send(command, context.CancellationToken);
    }
}
