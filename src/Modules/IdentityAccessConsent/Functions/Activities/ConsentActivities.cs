using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Consents;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Functions;

public sealed class ConsentActivities
{
    private readonly IMediator _mediator;

    public ConsentActivities(IMediator mediator)
    {
        _mediator = mediator;
    }

    [Function(nameof(IssueConsentActivity))]
    public Task<ConsentResult> IssueConsentActivity([ActivityTrigger] IssueConsentCommand command, FunctionContext context)
        => _mediator.Send(command, context.CancellationToken);

    [Function(nameof(RevokeConsentActivity))]
    public Task<ConsentResult> RevokeConsentActivity([ActivityTrigger] RevokeConsentCommand command, FunctionContext context)
        => _mediator.Send(command, context.CancellationToken);

    [Function(nameof(RenewConsentActivity))]
    public Task<ConsentResult> RenewConsentActivity([ActivityTrigger] RenewConsentCommand command, FunctionContext context)
        => _mediator.Send(command, context.CancellationToken);
}
