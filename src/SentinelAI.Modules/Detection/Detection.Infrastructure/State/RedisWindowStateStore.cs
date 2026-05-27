using Detection.Domain.Interfaces;
using StackExchange.Redis;

namespace Detection.Infrastructure.State;

public sealed class RedisWindowStateStore(IConnectionMultiplexer redis) : IWindowStateStore
{
    private readonly IDatabase _db = redis.GetDatabase();

    public async Task<long> IncrementAsync(string key, TimeSpan ttl, CancellationToken ct)
    {
        var count = await _db.StringIncrementAsync(key);
        if (count == 1)
            await _db.KeyExpireAsync(key, ttl);
        return count;
    }

    public async Task<long> GetWindowCountAsync(
        string currentKey, string previousKey, CancellationToken ct)
    {
        var results = await _db.StringGetAsync([currentKey, previousKey]);
        var current  = results[0].HasValue ? (long)results[0] : 0;
        var previous = results[1].HasValue ? (long)results[1] : 0;
        return current + previous;
    }

    public async Task AddToHllAsync(string key, string value, TimeSpan ttl, CancellationToken ct)
    {
        await _db.HyperLogLogAddAsync(key, value);
        await _db.KeyExpireAsync(key, ttl);
    }

    public async Task<long> GetHllCountAsync(string key, CancellationToken ct) =>
        await _db.HyperLogLogLengthAsync(key);
}
