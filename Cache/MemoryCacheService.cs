using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Zurvan.Config;

namespace Zurvan.Cache
{
    public class MemoryCacheService(IMemoryCache cache, IOptions<AppSettings> options)
    {
        private readonly AppSettings _appSettings = options.Value;

        public bool MemoryCacheTryGet<T>(string cacheKey, out T? value)
        {
            if (cache.TryGetValue(cacheKey, out T? cached))
            {
                {
                    value = cached;
                    return true;
                }
            }

            value = default;
            return false;
        }

        public void MemoryCacheSet<T>(string cacheKey, T data)
        {
            cache.Set(cacheKey, data, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_appSettings.CacheSetting.AbsoluteExpirationSeconds),
                SlidingExpiration = TimeSpan.FromSeconds(_appSettings.CacheSetting.SlidingExpirationSeconds)
            });
        }
    }
}
