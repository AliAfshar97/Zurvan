using Zurvan.Cache;
using Zurvan.Repository;

namespace Zurvan.Service;

public class ServiceContextService(
    ServiceContextRepository serviceContextRepository,
    RedisCacheService redisCacheService)
{
    public async Task<Entities.Service?> GetServiceByServiceName(string serviceName, string version)
    {
        var cacheKey = $"service:{serviceName.ToLowerInvariant()}:{version.ToLowerInvariant()}";

        var cachedService = await redisCacheService.TryGetAsync<Entities.Service>(cacheKey);
        if (cachedService is not null)
        {
            return cachedService;
        }

        var service = await serviceContextRepository
            .GetServiceByServiceName(serviceName, version);

        if (service != null)
        {
            await redisCacheService.SetAsync(cacheKey, service);
        }

        return service;
    }

    public async Task<IList<Entities.Service>?> GetServices()
    {
        const string cacheKey = "service:Services";

        var cachedServices = await redisCacheService.TryGetAsync<IList<Entities.Service>>(cacheKey);
        if (cachedServices is not null)
        {
            return cachedServices;
        }

        var services = await serviceContextRepository.GetServices();

        if (services.Any())
        {
            await redisCacheService.SetAsync(cacheKey, services);
        }

        return services;
    }

    public async Task<Entities.Service> AddService(Entities.Service service)
    {
        var result = await serviceContextRepository.AddService(service);

        await redisCacheService.RemoveAsync("service:Services");
        await redisCacheService.RemoveAsync(
            $"service:{result.Name.ToLowerInvariant()}:{result.Version.ToLowerInvariant()}");

        return result;
    }
}
