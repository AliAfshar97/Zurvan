using Zorvan.Cache;
using Zorvan.Entities;
using Zorvan.Repository;

namespace Zorvan.Service;

public class UserService
{
    private readonly UserRepository _userRepository;
    private readonly MemoryCacheService _memoryCacheService;

    public UserService(UserRepository userRepository, MemoryCacheService memoryCacheService)
    {
        _userRepository = userRepository;
        _memoryCacheService = memoryCacheService;

    }

    public async Task<User?> GetUserByApiKey(string key)
    {
        var cacheKey = $"user-key:{key}";

        if (_memoryCacheService.MemoryCacheTryGet(cacheKey, out User? cached))
        {
            return cached;
        }

        var user = await _userRepository.GetUserByApiKey(key);

        if (user != null)
        {
            _memoryCacheService.MemoryCacheSet(cacheKey, user);
        }
        return user;
    }



    public async Task<User?> GetUserById(int id)
    {
        var cacheKey = $"user-id:{id}";

        if (_memoryCacheService.MemoryCacheTryGet<User>(cacheKey, out var value)) return value;

        var user = await _userRepository.GetUserById(id);
        
        if (user != null)
        {
            _memoryCacheService.MemoryCacheSet(cacheKey, user);
        }
        return user;
    }

    

    public async Task<User?> GetUserByUsername(string username)
    {
        var user = await _userRepository.GetUserByUsername(username);
        return user;
    }
}