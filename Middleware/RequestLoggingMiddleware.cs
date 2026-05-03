using EsbOne.Entities;

using System;
using System.Diagnostics;

namespace EsbOne.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILoggerFactory factory)
    {
        _next = next;
        _logger = factory.CreateLogger("RequestLogger"); // 👈 مهم
    }

    public async Task Invoke(HttpContext context)
    {
        var sw = Stopwatch.StartNew();

        try
        {
            await _next(context);
        }
        finally
        {
            sw.Stop();

            var ip = context.Request.Headers["X-Forwarded-For"]
                .FirstOrDefault()?
                .Split(',')[0]
                .Trim()
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown";

            var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "-";

            var endpoint = context.Items.TryGetValue("Endpoint", out var ep)
                ? ep as ServiceEndpoint
                : null;

            var service = context.Items.TryGetValue("Service", out var sv)
                ? sv as Entities.Service
                : null;

            var user = context.Items.TryGetValue("User", out var us)
                ? us as User
                : null;

            context.Items.TryGetValue("AccessBy", out var accessBy);
            context.Items.TryGetValue("CorrelationId", out var internalCid);
            context.Items.TryGetValue("ExternalCorrelationId", out var externalCid);

            if (context.Response.StatusCode == 401)
            {
                _logger.LogWarning(
                    "HTTP {IP} {Method} {Path} {Status} {Elapsed}ms {Forwarded}",
                    ip,
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    sw.ElapsedMilliseconds,
                    forwarded
                );

            }
            else
            {
                _logger.LogInformation(
                    "HTTP {IP} {User} {Service} {version} {Endpoint} {AccessBy} {Method} {Path} {Status} {Elapsed}ms {CID} {ExternalCID} {Forwarded}",
                    ip,
                    user?.Name ?? "-",
                    service?.Name ?? "-",
                    service?.Version ?? "-",
                    endpoint?.Path ?? "-",
                    accessBy,
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    sw.ElapsedMilliseconds,
                    internalCid ?? "-",
                    externalCid ?? "-",
                    forwarded
                );
            }
        }
    }
}