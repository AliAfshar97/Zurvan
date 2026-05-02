using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;

using Azure.Core;

using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Exceptions;
using EsbOne.Repository;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;

namespace EsbOne.Service;

public class UserService
{
    private readonly UserRepository _userRepository;
    private readonly IMemoryCache _cache;

    public UserService(UserRepository userRepository,IMemoryCache cache)
    {
        _userRepository = userRepository;
        _cache = cache;
    }

    public async Task<User?> GetUserByApiKey(string key)
    {
        var cacheKey = $"user-key:{key}";

        if (_cache.TryGetValue(cacheKey, out User? cached))
        {
            return cached;
        }

        var user = await _userRepository.GetUserByApiKey(key);

        if (user != null)
        {
            _cache.Set(cacheKey, user, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
                SlidingExpiration = TimeSpan.FromMinutes(2)
            });
        }
        return user;
    }

    public async Task<User?> GetUserById(int id)
    {
        var cacheKey = $"user-id:{id}";

        if (_cache.TryGetValue(cacheKey, out User? cached))
        {
            return cached;
        }

        var user = await _userRepository.GetUserById(id);
        
        if (user != null)
        {
            _cache.Set(cacheKey, user, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
                SlidingExpiration = TimeSpan.FromMinutes(2)
            });
        }
        return user;
    }

    public async Task<User?> GetUserByUsername(string username)
    {
        var user = await _userRepository.GetUserByUsername(username);
        return user;
    }
}