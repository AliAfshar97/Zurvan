using Microsoft.EntityFrameworkCore;
using Serilog;
using Zurvan.Auth;
using Zurvan.Config;
using Zurvan.Context;
using Zurvan.Entities;
using Zurvan.Security.PasswordHashing;

namespace Zurvan.Hosting;

public static class AdminRoleInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IHostEnvironment environment)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var db = provider.GetRequiredService<EsbDbContext>();
        var config = provider.GetRequiredService<IConfiguration>();

        var adminRole = await EnsureRoleAsync(db, AdminAuthConstants.AdminRole);
        var superAdminRole = await EnsureRoleAsync(db, AdminAuthConstants.SuperAdminRole);

        var hasPrivilegedUser = await db.UserRoles.AnyAsync(ur =>
            ur.RoleId == adminRole.Id || ur.RoleId == superAdminRole.Id);
        if (hasPrivilegedUser)
            return;

        if (!environment.IsDevelopment())
        {
            Log.Warning(
                "No admin or super admin user found. Assign {SuperAdmin} or {Admin} in PostgreSQL before using the admin UI.",
                AdminAuthConstants.SuperAdminRole,
                AdminAuthConstants.AdminRole);
            return;
        }

        var bootstrap = config.GetSection("AdminAuth:Bootstrap").Get<AdminBootstrapSettings>();
        if (bootstrap?.Enabled != true ||
            string.IsNullOrWhiteSpace(bootstrap.Username) ||
            string.IsNullOrWhiteSpace(bootstrap.Password))
        {
            Log.Warning(
                "No privileged admin user found. Enable AdminAuth:Bootstrap in appsettings.Development.json " +
                "or assign the {Role} role to a user in the database.",
                AdminAuthConstants.SuperAdminRole);
            return;
        }

        var hasher = provider.GetRequiredService<IPasswordHasher>();
        var user = new User
        {
            UserName = bootstrap.Username.Trim(),
            Name = "Super Administrator",
            FullName = "Super Administrator",
            IsActive = true,
            PasswordHash = hasher.Hash(bootstrap.Password)
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = superAdminRole.Id });
        await db.SaveChangesAsync();

        Log.Warning(
            "Bootstrap super admin user '{Username}' was created. Disable AdminAuth:Bootstrap and change the password.",
            user.UserName);
    }

    private static async Task<Role> EnsureRoleAsync(EsbDbContext db, string roleName)
    {
        var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == roleName);
        if (role is not null)
            return role;

        role = new Role { Name = roleName };
        db.Roles.Add(role);
        await db.SaveChangesAsync();
        return role;
    }
}
