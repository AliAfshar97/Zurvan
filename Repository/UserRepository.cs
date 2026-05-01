using EsbOne.Entities;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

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
            var user = await _dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions).Include(x => x.UserRoles)
                .FirstOrDefaultAsync(x => x.ApiKeys.Any(x1 => x1.Key == key && x1.IsActive && x1.ExpiresAt > DateTime.Now));

            return user;
            //var apiKey = db.ApiKeys
            //    .FirstOrDefault(x => x.Key == key.ToString() && x.IsActive);
            //var x = await _dbContext.Users.FirstOrDefaultAsync(x => x.UserName == username && x.Password == password);
            //return x?.Id;
        }

        public async Task<User?> GetUserById(int id)
        {
            var user = await _dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions).Include(x => x.UserRoles)
                .FirstOrDefaultAsync(x => x.Id == id);

            return user;
        }

        public async Task<User?> GetUserByUsername(string username)
        {
            var user = await _dbContext.Users.Include(x => x.ApiKeys).Include(x => x.UserSubscriptions).Include(x => x.UserRoles)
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
