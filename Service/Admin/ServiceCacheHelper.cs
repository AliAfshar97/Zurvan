using Zurvan.Cache;
using Zurvan.Entities;

namespace Zurvan.Service.Admin;

public static class ServiceCacheHelper
{
    public static async Task InvalidateAsync(RedisCacheService cache, Entities.Service service)
    {
        await cache.RemoveAsync("service:Services");
        await cache.RemoveAsync(
            $"service:{service.Name.ToLowerInvariant()}:{service.Version.ToLowerInvariant()}");
    }

    public static Task InvalidateListAsync(RedisCacheService cache) =>
        cache.RemoveAsync("service:Services");
}
