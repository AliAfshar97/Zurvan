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
        public async Task<RefreshToken?> GetByValue(string refreshToken)
        {
            var result = await dbContext.RefreshTokens.Include(x=>x.User).FirstOrDefaultAsync(x =>x.Value==refreshToken);
            return result;
        }

        public async Task UpdateRefreshToken(RefreshToken storedToken)
        {
            var existing = await dbContext.RefreshTokens
                .FirstOrDefaultAsync(x => x.Id == storedToken.Id);

            if (existing == null)
                return;

            dbContext.Entry(existing).CurrentValues.SetValues(storedToken);

            await dbContext.SaveChangesAsync();
        }
    }
}
