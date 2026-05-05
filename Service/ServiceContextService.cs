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

    public async Task<IList<Entities.Service>?> GetServices()
    {
        var cacheKey = $"service:Services";

        if (memoryCacheService.MemoryCacheTryGet(cacheKey, out IList<Entities.Service>? cachedService))
        {
            return cachedService;
        }

        var service = await serviceContextRepository
            .GetServices();

        if (service.Any())
        {
            memoryCacheService.MemoryCacheSet(cacheKey, service);
        }

        return service;
    }


    public async Task<Entities.Service> AddService(Entities.Service service)
    {
        var result = await serviceContextRepository.AddService(service);
        return result;
    }
}