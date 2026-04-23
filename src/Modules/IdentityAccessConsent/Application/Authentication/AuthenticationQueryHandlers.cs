using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;
using MediatR;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Application.Authentication;

public sealed class GetAuthenticationChallengeStatusQueryHandler : IRequestHandler<GetAuthenticationChallengeStatusQuery, AuthenticationChallengeStatusResult>
{
    private readonly IAuthenticationChallengeRepository _challengeRepository;

    public GetAuthenticationChallengeStatusQueryHandler(IAuthenticationChallengeRepository challengeRepository)
    {
        _challengeRepository = challengeRepository;
    }

    public async Task<AuthenticationChallengeStatusResult> Handle(GetAuthenticationChallengeStatusQuery request, CancellationToken cancellationToken)
    {
        var challenge = await _challengeRepository.GetAsync(request.ChallengeId, cancellationToken)
            ?? throw new InvalidOperationException("Authentication challenge not found.");

        return new AuthenticationChallengeStatusResult(
            challenge.ChallengeId,
            challenge.UserId,
            challenge.Status.ToString(),
            challenge.FactorKind.ToString(),
            challenge.CreatedAtUtc,
            challenge.ExpiresAtUtc,
            challenge.CompletedAtUtc,
            challenge.AttemptCount,
            challenge.MaxAttempts,
            challenge.FailureReason);
    }
}
