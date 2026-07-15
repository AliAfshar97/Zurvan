namespace Zurvan.Config;

public class CaptchaSettings
{
    public bool Enabled { get; set; }
    public string Provider { get; set; } = "Recaptcha";
    public string SiteKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
}
