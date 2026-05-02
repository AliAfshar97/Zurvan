using EsbOne.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EsbOne.Repository
{
    public class UserSubscriptionRepository
    {
        private readonly EsbDbContext _dbContext;
        public UserSubscriptionRepository(EsbDbContext dbContext)
        {
            _dbContext = dbContext;
        }


        public async Task<UserSubscription?> GetSubscription(int userId , int serviceId)
        {
            var userSubscription = 
                    await _dbContext.Users.Include(x => x.UserSubscriptions).FirstOrDefaultAsync(x => x.Id == userId);

            return userSubscription?.UserSubscriptions.FirstOrDefault(x => x.ServiceId == serviceId);
            
        }


    }
}
