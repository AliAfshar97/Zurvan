using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository.Admin;

public class UserAdminRepository(EsbDbContext db)
{
    public Task<List<User>> GetAllAsync() =>
        db.Users.AsNoTracking().OrderBy(u => u.UserName).ToListAsync();

    public Task<User?> GetByIdAsync(int id) =>
        db.Users
            .Include(u => u.ApiKeys)
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Include(u => u.UserSubscriptions)
            .FirstOrDefaultAsync(u => u.Id == id);

    public async Task<User> CreateAsync(User user)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    public async Task UpdateAsync(User user)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) return;
        db.Users.Remove(user);
        await db.SaveChangesAsync();
    }

    public async Task<ApiKey> AddApiKeyAsync(ApiKey apiKey)
    {
        db.ApiKeys.Add(apiKey);
        await db.SaveChangesAsync();
        return apiKey;
    }

    public async Task DeleteApiKeyAsync(int id)
    {
        var apiKey = await db.ApiKeys.FindAsync(id);
        if (apiKey is null) return;
        db.ApiKeys.Remove(apiKey);
        await db.SaveChangesAsync();
    }
}
