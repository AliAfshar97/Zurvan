using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;
using Zurvan.Config;

namespace Zurvan.Cache;

public class RedisCacheService(
    IDistributedCache cache,
    IOptions<AppSettings> options,
    ILogger<RedisCacheService> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };

    private readonly AppSettings _appSettings = options.Value;

    public async Task<T?> TryGetAsync<T>(string cacheKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var bytes = await cache.GetAsync(cacheKey, cancellationToken);
            if (bytes is null or { Length: 0 })
                return default;

            return JsonSerializer.Deserialize<T>(bytes, JsonOptions);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable — cache read skipped for key {CacheKey}", cacheKey);
            return default;
        }
    }

    public async Task SetAsync<T>(string cacheKey, T data, CancellationToken cancellationToken = default)
    {
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions);
            await cache.SetAsync(cacheKey, bytes, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow =
                    TimeSpan.FromSeconds(_appSettings.CacheSetting.AbsoluteExpirationSeconds),
                SlidingExpiration = TimeSpan.FromSeconds(_appSettings.CacheSetting.SlidingExpirationSeconds)
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable — cache write skipped for key {CacheKey}", cacheKey);
        }
    }

    public async Task RemoveAsync(string cacheKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await cache.RemoveAsync(cacheKey, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable — cache remove skipped for key {CacheKey}", cacheKey);
        }
    }

    public async Task<T> GetOrSetAsync<T>(
        string cacheKey,
        Func<CancellationToken, Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default)
    {
        var cached = await TryGetAsync<T>(cacheKey, cancellationToken);
        if (cached is not null)
            return cached;

        var value = await factory(cancellationToken);
        try
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
            await cache.SetAsync(cacheKey, bytes, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl ?? TimeSpan.FromSeconds(_appSettings.CacheSetting.AbsoluteExpirationSeconds)
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Redis unavailable — cache write skipped for key {CacheKey}", cacheKey);
        }

        return value;
    }
}
