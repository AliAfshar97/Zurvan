using System.Text.Json;
using Zurvan.Security;

public class ApiLogContext
{
    public string? Node { get; set; }
    public string? Scheme { get; set; }
    public string? Protocol { get; set; }
    public string? IP { get; set; }
    public string? User { get; set; }
    public string? UserID { get; set; }

    public string? Service { get; set; }
    public string? Version { get; set; }
    public string? Endpoint { get; set; }

    public string? TokenType { get; set; }

    public string? Method { get; set; }
    public string? Path { get; set; }

    public int StatusCode { get; set; }
    public long ElapsedMs { get; set; }

    public string? InternalCID { get; set; }
    public string? ExternalCID { get; set; }

    public string? Forwarded { get; set; }
    public string? X_Forwarded_Host { get; set; }
    public string? X_Nginx_Node { get; set; }
    public string? X_Nginx_Request_Start { get; set; }
    public string? X_Forwarded_Proto { get; set; }
    public string? X_Forwarded_For { get; set; }
    public string Outcome { get; internal set; }
    public DateTime RequestInTime { get; internal set; }
    public DateTime RequestOutTime { get; internal set; }
    public string TargetUrl { get; internal set; }
    public DateTime ResponseInTime { get; internal set; }

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = false 
    };

    public string BuildLogJson()
    {
        return JsonSerializer.Serialize(this, _jsonOptions);
    }

    // 🔐 تولید hash (dependency inject میشه)
    public string ComputeHash(IMD5Hasher hasher)
    {
        return hasher.Hash(BuildLogJson());
    }
}