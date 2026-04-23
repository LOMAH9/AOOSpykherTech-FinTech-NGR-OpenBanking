using System.Collections.Concurrent;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.IdentityAccessConsent.Infrastructure.Persistence;

public sealed class InMemoryIdentityIdempotencyStore : IIdempotencyStore
{
    private readonly ConcurrentDictionary<string, bool> _processed = new(StringComparer.OrdinalIgnoreCase);

    public Task<bool> HasProcessedAsync(string key, CancellationToken cancellationToken)
    {
        return Task.FromResult(_processed.ContainsKey(key));
    }

    public Task MarkProcessedAsync(string key, CancellationToken cancellationToken)
    {
        _processed[key] = true;
        return Task.CompletedTask;
    }
}
