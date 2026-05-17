using Zurvan.Cache;
using Zurvan.Entities;
using Zurvan.Repository;

namespace Zurvan.Service;

public class UserService(UserRepository userRepository, MemoryCacheService memoryCacheService)
{
    public async Task<User?> GetUserByApiKey(string key)
    {
        var cacheKey = $"user-key:{key}";

        if (memoryCacheService.MemoryCacheTryGet(cacheKey, out User? cached))
        {
            return cached;
        }

        var user = await userRepository.GetUserByApiKey(key);

        if (user != null)
        {
            memoryCacheService.MemoryCacheSet(cacheKey, user);
        }
        return user;
    }



    public async Task<User?> GetUserById(int id)
    {
        var cacheKey = $"user-id:{id}";

        if (memoryCacheService.MemoryCacheTryGet<User>(cacheKey, out var value)) return value;

        var user = await userRepository.GetUserById(id);
        
        if (user != null)
        {
            memoryCacheService.MemoryCacheSet(cacheKey, user);
        }
        return user;
    }

    

    public async Task<User?> GetUserByUsername(string username)
    {
        var user = await userRepository.GetUserByUsername(username);
        return user;
    }
}