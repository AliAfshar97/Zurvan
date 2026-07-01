using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Zurvan.Config;

namespace Zurvan.Cache;

public class RedisCacheService
{
    private readonly IDatabase _db;
    private readonly AppSettings _appSettings;
    private readonly ILogger<RedisCacheService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReferenceHandler = ReferenceHandler.IgnoreCycles
    };

    public RedisCacheService(
        IConnectionMultiplexer redis,
        IOptions<AppSettings> options,
        ILogger<RedisCacheService> logger)
    {
        _db = redis.GetDatabase();
        _appSettings = options.Value;
        _logger = logger;
    }

    public async Task<T?> TryGetAsync<T>(string key, CancellationToken ct = default)
    {
        try
        {
            var value = await _db.StringGetAsync(key);

            if (!value.HasValue)
                return default;

            return JsonSerializer.Deserialize<T>(value!, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis read failed for key {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T data, TimeSpan? ttl = null, CancellationToken ct = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(data, JsonOptions);

            await _db.StringSetAsync(
                key,
                json,
                ttl ?? TimeSpan.FromSeconds(_appSettings.CacheSetting.AbsoluteExpirationSeconds)
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis write failed for key {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken ct = default)
    {
        try
        {
            await _db.KeyDeleteAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis delete failed for key {Key}", key);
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
        await SetAsync(cacheKey, value, ttl, cancellationToken);
        return value;
    }
}
