namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Collections.Domain;

public interface ICollectionRepository
{
    Task AddAsync(CollectionAggregate aggregate, CancellationToken cancellationToken);
    Task<CollectionAggregate?> GetByIdAsync(string collectionId, CancellationToken cancellationToken);
    Task UpdateAsync(CollectionAggregate aggregate, CancellationToken cancellationToken);
}
