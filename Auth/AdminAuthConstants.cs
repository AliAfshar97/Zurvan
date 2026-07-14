namespace Zurvan.Auth;

public static class AdminAuthConstants
{
    public const string Scheme = "Admin";
    public const string Policy = "Admin";
    public const string SuperAdminPolicy = "SuperAdmin";
    public const string AdminRole = "Admin";
    public const string SuperAdminRole = "SuperAdmin";
    public const string CookieName = "Zurvan.Admin.Auth";

    public static bool IsPrivilegedRole(string roleName) =>
        roleName.Equals(AdminRole, StringComparison.OrdinalIgnoreCase) ||
        roleName.Equals(SuperAdminRole, StringComparison.OrdinalIgnoreCase);
}
