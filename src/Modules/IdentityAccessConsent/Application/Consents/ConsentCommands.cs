using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Consents;

public sealed record IssueConsentCommand(
    string ConsentId,
    string MerchantId,
    string PartnerId,
    string Scope,
    DateTimeOffset ExpiresAtUtc) : IRequest<ConsentResult>;

public sealed record RevokeConsentCommand(string ConsentId) : IRequest<ConsentResult>;

public sealed record RenewConsentCommand(string ConsentId, DateTimeOffset NewExpiresAtUtc) : IRequest<ConsentResult>;

public sealed record ConsentResult(string ConsentId, string Status, DateTimeOffset ExpiresAtUtc);

public sealed class IssueConsentCommandHandler : IRequestHandler<IssueConsentCommand, ConsentResult>
{
    private readonly IConsentRepository _repository;

    public IssueConsentCommandHandler(IConsentRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConsentResult> Handle(IssueConsentCommand request, CancellationToken cancellationToken)
    {
        var consent = ConsentRecord.Issue(
            request.ConsentId,
            request.MerchantId,
            request.PartnerId,
            request.Scope,
            DateTimeOffset.UtcNow,
            request.ExpiresAtUtc);

        await _repository.AddAsync(consent, cancellationToken);
        return new ConsentResult(consent.ConsentId, consent.Status, consent.ExpiresAtUtc);
    }
}

public sealed class RevokeConsentCommandHandler : IRequestHandler<RevokeConsentCommand, ConsentResult>
{
    private readonly IConsentRepository _repository;

    public RevokeConsentCommandHandler(IConsentRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConsentResult> Handle(RevokeConsentCommand request, CancellationToken cancellationToken)
    {
        var consent = await _repository.GetAsync(request.ConsentId, cancellationToken)
            ?? throw new InvalidOperationException("Consent not found");

        consent.Revoke();
        await _repository.UpdateAsync(consent, cancellationToken);
        return new ConsentResult(consent.ConsentId, consent.Status, consent.ExpiresAtUtc);
    }
}

public sealed class RenewConsentCommandHandler : IRequestHandler<RenewConsentCommand, ConsentResult>
{
    private readonly IConsentRepository _repository;

    public RenewConsentCommandHandler(IConsentRepository repository)
    {
        _repository = repository;
    }

    public async Task<ConsentResult> Handle(RenewConsentCommand request, CancellationToken cancellationToken)
    {
        var consent = await _repository.GetAsync(request.ConsentId, cancellationToken)
            ?? throw new InvalidOperationException("Consent not found");

        consent.Renew(request.NewExpiresAtUtc);
        await _repository.UpdateAsync(consent, cancellationToken);
        return new ConsentResult(consent.ConsentId, consent.Status, consent.ExpiresAtUtc);
    }
}
