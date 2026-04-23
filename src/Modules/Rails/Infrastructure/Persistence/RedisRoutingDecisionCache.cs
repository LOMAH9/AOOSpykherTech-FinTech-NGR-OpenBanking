using System.Text.Json;
using AOOSpykherTech.Finance.OpenBankingNG.BuildingBlocks.Canonical;
using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Storage;
using AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Domain;

namespace AOOSpykherTech.Finance.OpenBankingNG.Modules.Rails.Infrastructure.Persistence;

public sealed class RedisRoutingDecisionCache : IRoutingDecisionCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IRedisCacheService _redisCache;

    public RedisRoutingDecisionCache(IRedisCacheService redisCache)
    {
        _redisCache = redisCache;
    }

    public async Task<RoutingDecision?> TryGetAsync(string cacheKey, CancellationToken cancellationToken)
    {
        var serialized = await _redisCache.GetStringAsync(cacheKey, cancellationToken);
        if (string.IsNullOrWhiteSpace(serialized))
        {
            return null;
        }

        return JsonSerializer.Deserialize<RoutingDecision>(serialized, JsonOptions);
    }

    public async Task SetAsync(string cacheKey, RoutingDecision decision, TimeSpan ttl, CancellationToken cancellationToken)
    {
        var serialized = JsonSerializer.Serialize(decision, JsonOptions);
        await _redisCache.SetStringAsync(cacheKey, serialized, ttl, cancellationToken);
    }
}
