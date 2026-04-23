namespace AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Persistence;

public interface IIdempotencyStore
{
    Task<bool> HasProcessedAsync(string key, CancellationToken cancellationToken);
    Task MarkProcessedAsync(string key, CancellationToken cancellationToken);
}
