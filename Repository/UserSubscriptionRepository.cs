using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository
{
    public class UserSubscriptionRepository(EsbDbContext dbContext)
    {
        public async Task<UserSubscription?> GetSubscription(int userId , int serviceId)
        {
            var userSubscription = 
                    await dbContext.Users.Include(x => x.UserSubscriptions).FirstOrDefaultAsync(x => x.Id == userId);

            return userSubscription?.UserSubscriptions.FirstOrDefault(x => x.ServiceId == serviceId);
            
        }


    }
}
