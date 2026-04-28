using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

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
