using System.Collections.Concurrent;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Persistence;

public sealed class InMemoryAuthenticationChallengeRepository : IAuthenticationChallengeRepository
{
    private readonly ConcurrentDictionary<string, AuthenticationChallenge> _store = new(StringComparer.OrdinalIgnoreCase);

    public Task AddAsync(AuthenticationChallenge challenge, CancellationToken cancellationToken)
    {
        if (challenge is null)
        {
            throw new ArgumentNullException(nameof(challenge));
        }

        if (!_store.TryAdd(challenge.ChallengeId, challenge))
        {
            throw new InvalidOperationException("Challenge already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<AuthenticationChallenge?> GetAsync(string challengeId, CancellationToken cancellationToken)
    {
        _store.TryGetValue(challengeId, out var challenge);
        return Task.FromResult(challenge);
    }

    public Task UpdateAsync(AuthenticationChallenge challenge, CancellationToken cancellationToken)
    {
        if (challenge is null)
        {
            throw new ArgumentNullException(nameof(challenge));
        }

        _store[challenge.ChallengeId] = challenge;
        return Task.CompletedTask;
    }
}
