using EsbOne.Repository;

using Microsoft.Extensions.Caching.Memory;

namespace EsbOne.Service;

public class ServiceContextService
{
    private readonly ServiceContextRepository _serviceContextRepository;
    private readonly IMemoryCache _cache;

    public ServiceContextService(
        ServiceContextRepository serviceContextRepository,
        IMemoryCache cache)
    {
        _serviceContextRepository = serviceContextRepository;
        _cache = cache;
    }

    public async Task<Entities.Service?> GetServiceByServiceName(string serviceName, string version)
    {
        var cacheKey = $"service:{serviceName}:{version}";

        if (_cache.TryGetValue(cacheKey, out Entities.Service? cachedService))
        {
            return cachedService;
        }

        var service = await _serviceContextRepository
            .GetServiceByServiceName(serviceName, version);

        if (service != null)
        {
            _cache.Set(cacheKey, service, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10), // metadata زیاد تغییر نمی‌کنه
                SlidingExpiration = TimeSpan.FromMinutes(5)
            });
        }

        return service;
    }
}