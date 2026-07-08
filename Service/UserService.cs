using Zurvan.Cache;
using Zurvan.Entities;
using Zurvan.Repository;

namespace Zurvan.Service;

public class UserService(UserRepository userRepository, RedisCacheService redisCacheService)
{
    public async Task<User?> GetUserByApiKey(string key)
    {
        var cacheKey = $"user-key:{key}";

        var cached = await redisCacheService.TryGetAsync<User>(cacheKey);
        if (cached is not null)
        {
            return cached;
        }

        //Todo : Exception In Here when Send an ApiKey !!!
        var user = await userRepository.GetUserByApiKey(key);

        if (user != null)
        {
            await redisCacheService.SetAsync(cacheKey, user);
        }

        return user;
    }

    public async Task<User?> GetUserById(int id)
    {
        var cacheKey = $"user-id:{id}";

        var cached = await redisCacheService.TryGetAsync<User>(cacheKey);
        if (cached is not null)
        {
            return cached;
        }

        var user = await userRepository.GetUserById(id);

        if (user != null)
        {
            await redisCacheService.SetAsync(cacheKey, user);
        }

        return user;
    }

    public async Task<User?> GetUserByUsername(string username)
    {
        var user = await userRepository.GetUserByUsername(username);
        return user;
    }
}
