using EsbOne.Cache;
using EsbOne.Repository;

using Microsoft.Extensions.Caching.Memory;

namespace EsbOne.Service;

public class ServiceContextService(
    ServiceContextRepository serviceContextRepository,
    MemoryCacheService memoryCacheService)
{
    public async Task<Entities.Service?> GetServiceByServiceName(string serviceName, string version)
    {
        var cacheKey = $"service:{serviceName}:{version}";

        if (memoryCacheService.MemoryCacheTryGet(cacheKey, out Entities.Service? cachedService))
        {
            return cachedService;
        }

        var service = await serviceContextRepository
            .GetServiceByServiceName(serviceName, version);

        if (service != null)
        {
            memoryCacheService.MemoryCacheSet(cacheKey, service);
        }

        return service;
    }
}