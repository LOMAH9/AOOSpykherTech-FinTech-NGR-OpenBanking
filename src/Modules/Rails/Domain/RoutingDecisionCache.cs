using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

public interface IRoutingDecisionCache
{
    Task<RoutingDecision?> TryGetAsync(string cacheKey, CancellationToken cancellationToken);
    Task SetAsync(string cacheKey, RoutingDecision decision, TimeSpan ttl, CancellationToken cancellationToken);
}
