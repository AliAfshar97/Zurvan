using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography.X509Certificates;

using Azure.Core;

using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Exceptions;
using EsbOne.Repository;

using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EsbOne.Service;

public class UserService
{
    private readonly UserRepository _userRepository;

    public UserService(UserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<User?> GetUserByApiKey(string key)
    {
        var user = await _userRepository.GetUserByApiKey(key);
        return user;
    }

    public async Task<User?> GetUserById(int id)
    {
        var user = await _userRepository.GetUserById(id);
        return user;
    }

    public async Task<User?> GetUserByUsername(string username)
    {
        var user = await _userRepository.GetUserByUsername(username);
        return user;
    }
}