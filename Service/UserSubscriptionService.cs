using Zurvan.Entities;
using Zurvan.Repository;

namespace Zurvan.Service;

public class UserSubscriptionService(UserSubscriptionRepository userSubscriptionRepository)
{
    public async Task<UserSubscription?> GetSubscription(int userId, int serviceId)
    {
        var userSubscription = await userSubscriptionRepository.GetSubscription(userId, serviceId);
        return userSubscription;
    }
}