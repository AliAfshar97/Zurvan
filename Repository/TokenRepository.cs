using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository
{
    public class TokenRepository(EsbDbContext dbContext)
    {
        public async Task<int> Add(RefreshToken refreshToken)
        {
            dbContext.RefreshTokens.Add(refreshToken);
            var result =  dbContext.SaveChangesAsync();
            return await result;
        }

        //Todo : What About Add User
        public RefreshToken? GetByValue(string refreshToken)
        {
            var result = dbContext.RefreshTokens.Include(x=>x.User).FirstOrDefault(x =>x.Value==refreshToken);
            return result;
        }
    }
}
