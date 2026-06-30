using System.Text.Json;

namespace Zurvan.Extensions;

public static class HttpContextExtensions
{

    public static string GetClientIp(this HttpContext context)
    {
        return context.Request.Headers["X-Forwarded-For"]
                   .FirstOrDefault()?
                   .Split(',')[0]
                   .Trim()
               ?? context.Connection.RemoteIpAddress?.ToString()
               ?? "unknown";
    }
}