using System.Collections.Concurrent;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Infrastructure.Persistence;

public sealed class InMemoryCollectionRepository : ICollectionRepository
{
    private readonly ConcurrentDictionary<string, CollectionAggregate> _store = new(StringComparer.OrdinalIgnoreCase);

    public Task AddAsync(CollectionAggregate aggregate, CancellationToken cancellationToken)
    {
        if (!_store.TryAdd(aggregate.CollectionId, aggregate))
        {
            throw new InvalidOperationException($"Collection {aggregate.CollectionId} already exists.");
        }

        return Task.CompletedTask;
    }

    public Task<CollectionAggregate?> GetByIdAsync(string collectionId, CancellationToken cancellationToken)
    {
        _store.TryGetValue(collectionId, out var aggregate);
        return Task.FromResult(aggregate);
    }

    public Task UpdateAsync(CollectionAggregate aggregate, CancellationToken cancellationToken)
    {
        _store[aggregate.CollectionId] = aggregate;
        return Task.CompletedTask;
    }
}
