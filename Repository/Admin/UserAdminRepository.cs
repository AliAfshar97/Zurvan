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

    public Task<User?> GetByUsernameForAuthAsync(string username) =>
        db.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.UserName == username);

    public Task<List<Role>> GetAllRolesAsync() =>
        db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync();

    public Task<Role?> GetRoleByNameAsync(string roleName) =>
        db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Name == roleName);

    public Task<Role?> GetRoleByIdAsync(int id) =>
        db.Roles.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<User>> GetUsersWithRoleAsync(string roleName) =>
        db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Where(u => u.UserRoles.Any(ur => ur.Role.Name == roleName))
            .OrderBy(u => u.UserName)
            .ToListAsync();

    public Task<List<User>> GetActiveUsersWithoutRoleAsync(string roleName) =>
        db.Users
            .AsNoTracking()
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .Where(u => u.IsActive && !u.UserRoles.Any(ur => ur.Role.Name == roleName))
            .OrderBy(u => u.UserName)
            .ToListAsync();

    public async Task AssignRoleAsync(int userId, int roleId)
    {
        if (await db.UserRoles.AnyAsync(ur => ur.UserId == userId && ur.RoleId == roleId))
            return;

        db.UserRoles.Add(new UserRole { UserId = userId, RoleId = roleId });
        await db.SaveChangesAsync();
    }

    public async Task RemoveRoleAsync(int userId, int roleId)
    {
        var userRole = await db.UserRoles.FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == roleId);
        if (userRole is null)
            return;

        db.UserRoles.Remove(userRole);
        await db.SaveChangesAsync();
    }
}
