namespace ProExam.Application.Common.Interfaces;

public interface IRedisSessionService
{
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null);
    Task<T?> GetAsync<T>(string key);
    Task RemoveAsync(string key);
    Task<bool> KeyExistsAsync(string key);
}
