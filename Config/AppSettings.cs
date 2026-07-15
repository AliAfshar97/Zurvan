namespace Zurvan.Config
{
    public class AppSettings
    {
        public ConnectionStrings ConnectionStrings { get; set; }
        public Logging Logging { get; set; }
        public Gateway Gateway { get; set; }
        public Security Security { get; set; }
    public CacheSetting CacheSetting { get; set; }
    public MonitoringCacheSetting MonitoringCache { get; set; }
    public AdminAuthSettings AdminAuth { get; set; }
    public CaptchaSettings Captcha { get; set; }
    public Redis Redis { get; set; }
}

public class MonitoringCacheSetting
{
    public int LiveStatsSeconds { get; set; } = 15;
    public int OperationsCenterSeconds { get; set; } = 15;
    public int ThreatsSeconds { get; set; } = 30;
    public int PortalUsageSeconds { get; set; } = 30;
}

    public class ConnectionStrings
    {
        public string Default { get; set; }
    }

    public class Logging
    {
        public LogLevel LogLevel { get; set; }
    }

    public class LogLevel
    {
        public string Default { get; set; }
        public string MicrosoftAspNetCore { get; set; }
    }

    public class Gateway
    {
        public string NodeName { get; set; }
        public bool EnableResponseTransformation { get; set; }
        public Listener Listener { get; set; }
        public TLS TLS { get; set; }
        public HeaderPolicy Headers { get; set; }
        public Tracing Tracing { get; set; }
        public int Timeout { get; set; }
        public List<Route> Routes { get; set; }
    }

    public class TLS
    {
        public bool SkipCertificateValidation { get; set; }
        public string Protocols { get; set; }

    }

    public class Listener
    {
        public string Host { get; set; }
        public int Port { get; set; }
    }

    public class HeaderPolicy
    {
        public RequestHeaders Request { get; set; }
        public ResponseHeaders Response { get; set; }
    }

    public class RequestHeaders
    {
        public List<string> Allowed { get; set; }
    }

    public class ResponseHeaders
    {
        public List<string> Blocked { get; set; }
    }

    public class Tracing
    {
        public string InternalCorrelationHeader { get; set; }
        public string ExternalCorrelationHeader { get; set; }
        public bool GenerateIfMissing { get; set; }
        public bool LogToResponseHeader { get; set; }
    }

    public class Route
    {
        public string Path { get; set; }
        public string Downstream { get; set; }
    }


    public class CacheSetting
    {
        public int AbsoluteExpirationSeconds { get; set; }
        public int SlidingExpirationSeconds { get; set; }
    }

    public class Redis
    {
        public string Configuration { get; set; }
        public string InstanceName { get; set; }
    }

    public class Security
    {
        public Jwt Jwt { get; set; }
        public PasswordHash PasswordHashing { get; set; }
        public RefreshToken RefreshToken { get; set; }
    }

    public class Jwt
    {
        public int AccessTokenLifetimeSeconds { get; set; }
        public string Issuer { get; set; }
        public string Audience { get; set; }
        public SigningKey SigningKey { get; set; }
    }

    public class SigningKey
    {
        public string Type { get; set; }
        public string Path { get; set; }
        public string Password { get; set; }
    }

    public class RefreshToken
    {
        public int LifetimeDays { get; set; }
        public bool ReuseProtection { get; set; }
    }

    public class PasswordHash
    {
        public int MemorySize { get; set; }
        public int Iterations { get; set; }
        public int DegreeOfParallelism { get; set; }
        public int SaltSize { get; set; }
        public int HashSize { get; set; }
    }

    public class Cors
    {
        public List<string> AllowedOrigins { get; set; }
        public List<string> AllowedMethods { get; set; }
        public List<string> AllowedHeaders { get; set; }
        public bool AllowCredentials { get; set; }
    }
}
