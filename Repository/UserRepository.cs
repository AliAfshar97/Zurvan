using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository
{
    public class UserRepository(EsbDbContext dbContext)
    {
        public bool UserIsValid(string username, string passwordHash)
        {
            if (fnc1() && fnc2())
            {

            }

            return  dbContext.Users.Any(x => x.UserName == username && x.PasswordHash == passwordHash);

        }

        public async Task<int?> GetIdByUsernamePassword(string username, string passwordHash)
        {
            var x= await dbContext.Users.FirstOrDefaultAsync(x => x.UserName == username && x.PasswordHash == passwordHash);
            return x?.Id;
        }

        public async Task<User?> GetUserByApiKey(string key)
        {
            var user = await dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions)
                .ThenInclude(x => x.SubscriptionSchema)
                .Include(x => x.UserRoles)
                .FirstOrDefaultAsync(x => x.ApiKeys.Any(x1 => x1.Key == key && x1.IsActive && x1.ExpiresAt > DateTime.UtcNow));

            return user;
            //var apiKey = db.ApiKeys
            //    .FirstOrDefault(x => x.Key == key.ToString() && x.IsActive);
            //var x = await _dbContext.Users.FirstOrDefaultAsync(x => x.UserName == username && x.Password == password);
            //return x?.Id;
        }

        public async Task<User?> GetUserById(int id)
        {
            var user = await dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions)
                .ThenInclude(x=>x.SubscriptionSchema)
                .Include(x => x.UserRoles)
                .FirstOrDefaultAsync(x => x.Id == id);

            return user;
        }

        public async Task<User?> GetUserByUsername(string username)
        {
            var user = await dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions).Include(x => x.UserRoles)
                .FirstOrDefaultAsync(x => x.UserName == username);

            return user;
        }


        private bool fnc1()
        {
            return true;
        }

        private bool fnc2()
        {
            return true;
        }
    }
}
