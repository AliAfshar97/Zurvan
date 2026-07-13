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

        var adminRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == AdminAuthConstants.AdminRole);
        if (adminRole is null)
        {
            adminRole = new Role { Name = AdminAuthConstants.AdminRole };
            db.Roles.Add(adminRole);
            await db.SaveChangesAsync();
        }

        var hasAdminUser = await db.UserRoles.AnyAsync(ur => ur.RoleId == adminRole.Id);
        if (hasAdminUser)
            return;

        if (!environment.IsDevelopment())
        {
            Log.Warning(
                "No admin user found. Assign the {Role} role to a user in PostgreSQL before using the admin UI.",
                AdminAuthConstants.AdminRole);
            return;
        }

        var bootstrap = config.GetSection("AdminAuth:Bootstrap").Get<AdminBootstrapSettings>();
        if (bootstrap?.Enabled != true ||
            string.IsNullOrWhiteSpace(bootstrap.Username) ||
            string.IsNullOrWhiteSpace(bootstrap.Password))
        {
            Log.Warning(
                "No admin user found. Enable AdminAuth:Bootstrap in appsettings.Development.json " +
                "or assign the {Role} role to a user in the database.",
                AdminAuthConstants.AdminRole);
            return;
        }

        var hasher = provider.GetRequiredService<IPasswordHasher>();
        var user = new User
        {
            UserName = bootstrap.Username.Trim(),
            Name = "Administrator",
            FullName = "Administrator",
            IsActive = true,
            PasswordHash = hasher.Hash(bootstrap.Password)
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();

        db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = adminRole.Id });
        await db.SaveChangesAsync();

        Log.Warning(
            "Bootstrap admin user '{Username}' was created. Disable AdminAuth:Bootstrap and change the password.",
            user.UserName);
    }
}
