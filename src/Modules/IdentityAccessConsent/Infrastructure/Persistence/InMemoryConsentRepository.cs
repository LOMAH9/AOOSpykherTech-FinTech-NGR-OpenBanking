using System.Collections.Concurrent;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Persistence;

public sealed class InMemoryConsentRepository : IConsentRepository
{
    private readonly ConcurrentDictionary<string, ConsentRecord> _store = new(StringComparer.OrdinalIgnoreCase);

    public Task AddAsync(ConsentRecord consent, CancellationToken cancellationToken)
    {
        if (!_store.TryAdd(consent.ConsentId, consent))
        {
            throw new InvalidOperationException("Consent already exists");
        }

        return Task.CompletedTask;
    }

    public Task<ConsentRecord?> GetAsync(string consentId, CancellationToken cancellationToken)
    {
        _store.TryGetValue(consentId, out var consent);
        return Task.FromResult(consent);
    }

    public Task UpdateAsync(ConsentRecord consent, CancellationToken cancellationToken)
    {
        _store[consent.ConsentId] = consent;
        return Task.CompletedTask;
    }
}
