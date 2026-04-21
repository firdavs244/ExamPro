using System.Text.Json;
using StackExchange.Redis;

namespace ExamPro.Web.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null);
    Task RemoveAsync(string key);
    Task<bool> ExistsAsync(string key);
    Task<long> IncrementAsync(string key);
    IDatabase Db { get; }
}

public class CacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    private readonly IConnectionMultiplexer _mux;
    public CacheService(IConnectionMultiplexer mux) { _mux = mux; }
    public IDatabase Db => _mux.GetDatabase();

    public async Task<T?> GetAsync<T>(string key)
    {
        var v = await Db.StringGetAsync(key);
        if (v.IsNullOrEmpty) return default;
        try { return JsonSerializer.Deserialize<T>(v!, JsonOpts); }
        catch { return default; }
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? ttl = null)
        => Db.StringSetAsync(key, JsonSerializer.Serialize(value, JsonOpts), ttl);

    public Task RemoveAsync(string key) => Db.KeyDeleteAsync(key).ContinueWith(_ => { });
    public Task<bool> ExistsAsync(string key) => Db.KeyExistsAsync(key);
    public Task<long> IncrementAsync(string key) => Db.StringIncrementAsync(key);
}
