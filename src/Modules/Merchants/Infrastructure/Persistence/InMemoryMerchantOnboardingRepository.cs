using System.Collections.Concurrent;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Merchants.Infrastructure.Persistence;

public sealed class InMemoryMerchantOnboardingRepository : IMerchantOnboardingRepository
{
    private readonly ConcurrentDictionary<string, MerchantOnboardingAggregate> _store = new(StringComparer.OrdinalIgnoreCase);

    public Task AddAsync(MerchantOnboardingAggregate aggregate, CancellationToken cancellationToken)
    {
        if (!_store.TryAdd(aggregate.OnboardingId, aggregate))
        {
            throw new InvalidOperationException("Onboarding already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<MerchantOnboardingAggregate?> GetAsync(string onboardingId, CancellationToken cancellationToken)
    {
        _store.TryGetValue(onboardingId, out var aggregate);
        return Task.FromResult(aggregate);
    }

    public Task UpdateAsync(MerchantOnboardingAggregate aggregate, CancellationToken cancellationToken)
    {
        _store[aggregate.OnboardingId] = aggregate;
        return Task.CompletedTask;
    }
}
