using Microsoft.Extensions.Caching.Distributed;
using ProExam.Application.Common.Interfaces;
using System.Text.Json;

namespace ProExam.Infrastructure.Cache;

public class MemorySessionService : IRedisSessionService
{
    private readonly IDistributedCache _cache;

    public MemorySessionService(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null)
    {
        var json = JsonSerializer.Serialize(value);
        var options = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = expiry ?? TimeSpan.FromHours(2)
        };
        await _cache.SetStringAsync(key, json, options);
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var value = await _cache.GetStringAsync(key);
        return value is null ? default : JsonSerializer.Deserialize<T>(value);
    }

    public async Task RemoveAsync(string key)
    {
        await _cache.RemoveAsync(key);
    }

    public async Task<bool> KeyExistsAsync(string key)
    {
        var value = await _cache.GetStringAsync(key);
        return value is not null;
    }
}
