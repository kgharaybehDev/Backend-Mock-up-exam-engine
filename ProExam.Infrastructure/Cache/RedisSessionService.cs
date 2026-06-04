using ProExam.Application.Common.Interfaces;
using StackExchange.Redis;
using System.Text.Json;

namespace ProExam.Infrastructure.Cache;

public class RedisSessionService : IRedisSessionService
{
    private readonly IDatabase _redis;

    public RedisSessionService(IConnectionMultiplexer connectionMultiplexer)
    {
        _redis = connectionMultiplexer.GetDatabase();
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var json = JsonSerializer.Serialize(value);
        await _redis.StringSetAsync(key, json, expiry ?? TimeSpan.FromHours(2));
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _redis.StringGetAsync(key);
        return value.HasValue ? JsonSerializer.Deserialize<T>(value!) : default;
    }

    public async Task RemoveAsync(string key)
    {
        await _redis.KeyDeleteAsync(key);
    }

    public async Task<bool> KeyExistsAsync(string key)
    {
        return await _redis.KeyExistsAsync(key);
    }
}
