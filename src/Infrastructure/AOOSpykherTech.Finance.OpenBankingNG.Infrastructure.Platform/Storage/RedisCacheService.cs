using AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Configuration;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace AOOSpykherTech.Finance.OpenBankingNG.Infrastructure.Platform.Storage;

public interface IRedisCacheService
{
    Task SetStringAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken);
    Task<string?> GetStringAsync(string key, CancellationToken cancellationToken);
    Task<string?> ConsumeTicketAsync(string ticketId);
}

public sealed class RedisCacheService : IRedisCacheService, IAsyncDisposable
{
    private readonly ConnectionMultiplexer _redis;
    private readonly IDatabase _database;

    public RedisCacheService(IOptions<RedisOptions> options)
    {
        _redis = ConnectionMultiplexer.Connect(options.Value.ConnectionString);
        _database = _redis.GetDatabase();
    }

    public async Task SetStringAsync(string key, string value, TimeSpan ttl, CancellationToken cancellationToken)
    {
        await _database.StringSetAsync(key, value, ttl);
    }

    public async Task<string?> GetStringAsync(string key, CancellationToken cancellationToken)
    {
        var value = await _database.StringGetAsync(key);
        return value.HasValue ? value.ToString() : null;
    }

    // Using StackExchange.Redis for an atomic 'Get and Delete'
    public async Task<string?> ConsumeTicketAsync(string ticketId)
    {
        // The Lua script ensures the check and delete happen atomically in Redis
        string luaScript = @"
            local val = redis.call('GET', KEYS[1])
            if val then
                redis.call('DEL', KEYS[1])
            end
            return val";

        var result = await _database.ScriptEvaluateAsync(luaScript, new RedisKey[] { ticketId });
        return (string?)result;
    }

    public async ValueTask DisposeAsync()
    {
        await _redis.CloseAsync();
        _redis.Dispose();
    }
}
