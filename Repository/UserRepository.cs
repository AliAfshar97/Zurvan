using EsbOne.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

using Polly;

namespace EsbOne.Repository
{
    public class UserRepository
    {
        private readonly EsbDbContext _dbContext;
        public UserRepository(EsbDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public bool UserIsValid(string username, string password)
        {
            if (fnc1() && fnc2())
            {

            }

            return  _dbContext.Users.Any(x => x.UserName == username && x.Password == password);

        }

        public async Task<int?> GetIdByUsernamePassword(string username, string password)
        {
            var x= await _dbContext.Users.FirstOrDefaultAsync(x => x.UserName == username && x.Password == password);
            return x?.Id;
        }

        public async Task<User?> GetUserByApiKey(string key)
        {
            var user = await _dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions).Include(x => x.Roles)
                .FirstOrDefaultAsync(x => x.ApiKeys.Any(x1 => x1.Key == key && x1.IsActive));

            return user;
            //var apiKey = db.ApiKeys
            //    .FirstOrDefault(x => x.Key == key.ToString() && x.IsActive);
            //var x = await _dbContext.Users.FirstOrDefaultAsync(x => x.UserName == username && x.Password == password);
            //return x?.Id;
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
