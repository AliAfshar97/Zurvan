using Zorvan.Entities;
using Zorvan.Repository;

namespace Zorvan.Service;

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