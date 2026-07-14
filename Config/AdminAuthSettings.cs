namespace Zurvan.Config;

public class AdminAuthSettings
{
    public int MaxFailedAttempts { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public int SessionHours { get; set; } = 8;
    public AdminBootstrapSettings? Bootstrap { get; set; }
}

public class AdminBootstrapSettings
{
    public bool Enabled { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
