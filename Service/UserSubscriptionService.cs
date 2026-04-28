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

public class UserSubscriptionService
{
    private readonly UserSubscriptionRepository _userSubscriptionRepository;

    public UserSubscriptionService(UserSubscriptionRepository userSubscriptionRepository)
    {
        _userSubscriptionRepository = userSubscriptionRepository;
    }

    public async Task<UserSubscription?> GetSubscription(int userId, int serviceId)
    {
        var userSubscription = await _userSubscriptionRepository.GetSubscription(userId, serviceId);
        return userSubscription;
    }
}