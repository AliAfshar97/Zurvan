using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Zurvan.Auth;
using Zurvan.Config;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.Security.PasswordHashing;

namespace Zurvan.Service;

public class AdminAuthService(
    UserAdminRepository users,
    IPasswordHasher passwordHasher,
    IMemoryCache cache,
    IOptions<AppSettings> options)
{
    private readonly AdminAuthSettings _settings = options.Value.AdminAuth ?? new AdminAuthSettings();

    public async Task<AdminLoginResult> SignInAsync(HttpContext httpContext, string username, string password)
    {
        var normalizedUsername = username.Trim();
        if (string.IsNullOrEmpty(normalizedUsername) || string.IsNullOrEmpty(password))
            return AdminLoginResult.InvalidCredentials();

        if (IsLockedOut(normalizedUsername))
            return AdminLoginResult.LockedOut(_settings.LockoutMinutes);

        var user = await users.GetByUsernameForAuthAsync(normalizedUsername);
        if (user is null || !user.IsActive || !CanAccessAdminPanel(user))
        {
            RegisterFailedAttempt(normalizedUsername);
            return AdminLoginResult.InvalidCredentials();
        }

        if (!passwordHasher.Verify(password, user.PasswordHash))
        {
            RegisterFailedAttempt(normalizedUsername);
            return AdminLoginResult.InvalidCredentials();
        }

        ClearFailedAttempts(normalizedUsername);

        var claims = new List<Claim>
        {
            new("id", user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.GivenName, user.Name ?? user.FullName ?? user.UserName)
        };

        foreach (var role in user.UserRoles.Select(ur => ur.Role.Name).Distinct(StringComparer.OrdinalIgnoreCase))
            claims.Add(new Claim(ClaimTypes.Role, role));

        var identity = new ClaimsIdentity(claims, AdminAuthConstants.Scheme);
        var principal = new ClaimsPrincipal(identity);

        await httpContext.SignInAsync(
            AdminAuthConstants.Scheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(_settings.SessionHours)
            });

        return AdminLoginResult.Success();
    }

    public Task SignOutAsync(HttpContext httpContext) =>
        httpContext.SignOutAsync(AdminAuthConstants.Scheme);

    private static bool CanAccessAdminPanel(User user) =>
        user.UserRoles.Any(ur =>
            ur.Role.Name.Equals(AdminAuthConstants.AdminRole, StringComparison.OrdinalIgnoreCase) ||
            ur.Role.Name.Equals(AdminAuthConstants.SuperAdminRole, StringComparison.OrdinalIgnoreCase));

    private bool IsLockedOut(string username)
    {
        return cache.TryGetValue(LockoutCacheKey(username), out DateTimeOffset lockedUntil)
               && lockedUntil > DateTimeOffset.UtcNow;
    }

    private void RegisterFailedAttempt(string username)
    {
        var failures = cache.GetOrCreate(FailureCacheKey(username), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_settings.LockoutMinutes);
            return 0;
        });

        failures++;
        cache.Set(FailureCacheKey(username), failures, TimeSpan.FromMinutes(_settings.LockoutMinutes));

        if (failures >= _settings.MaxFailedAttempts)
        {
            cache.Set(
                LockoutCacheKey(username),
                DateTimeOffset.UtcNow.AddMinutes(_settings.LockoutMinutes),
                TimeSpan.FromMinutes(_settings.LockoutMinutes));
        }
    }

    private void ClearFailedAttempts(string username)
    {
        cache.Remove(FailureCacheKey(username));
        cache.Remove(LockoutCacheKey(username));
    }

    private static string FailureCacheKey(string username) =>
        $"admin:login:failures:{username.ToLowerInvariant()}";

    private static string LockoutCacheKey(string username) =>
        $"admin:login:lockout:{username.ToLowerInvariant()}";
}

public sealed class AdminLoginResult
{
    public bool Succeeded { get; init; }
    public bool IsLockedOut { get; init; }
    public int LockoutMinutes { get; init; }

    public static AdminLoginResult Success() => new() { Succeeded = true };

    public static AdminLoginResult InvalidCredentials() => new();

    public static AdminLoginResult LockedOut(int minutes) =>
        new() { IsLockedOut = true, LockoutMinutes = minutes };
}
