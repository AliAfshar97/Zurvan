using EsbOne.Config;
using EsbOne.Entities;

using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace EsbOne.Cache
{
    public class MemoryCacheService
    {
        private readonly IMemoryCache _cache;
        private readonly AppSettings _appSettings;

        public MemoryCacheService(IMemoryCache cache,IOptions<AppSettings> options)
        {
            _cache = cache;
            _appSettings = options.Value;
        }
        public bool MemoryCacheTryGet<T>(string cacheKey, out T? value)
        {
            if (_cache.TryGetValue(cacheKey, out T? cached))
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
            _cache.Set(cacheKey, data, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(_appSettings.CacheSettings.AbsoluteExpirationMinutes),
                SlidingExpiration = TimeSpan.FromSeconds(_appSettings.CacheSettings.SlidingExpirationMinutes)
            });
        }
    }
}
