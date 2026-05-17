using Microsoft.EntityFrameworkCore;
using Zorvan.Context;
using Zorvan.Entities;

namespace Zorvan.Repository
{
    public class TokenRepository
    {
        private readonly EsbDbContext _dbContext;
        public TokenRepository(EsbDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<int> Add(RefreshToken refreshToken)
        {
            _dbContext.RefreshTokens.Add(refreshToken);
            var result =  _dbContext.SaveChangesAsync();
            return await result;
        }

        //Todo : What About Add User
        public RefreshToken? GetByValue(string refreshToken)
        {
            var result = _dbContext.RefreshTokens.Include(x=>x.User).FirstOrDefault(x =>x.Value==refreshToken);
            return result;
        }
    }
}
