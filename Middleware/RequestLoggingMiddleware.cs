using Microsoft.Extensions.Options;
using System.Diagnostics;
using Zurvan.Config;
using Zurvan.Context;
using Zurvan.Entities;
using Zurvan.Extensions;
using Zurvan.Security;
using Zurvan.Service;

namespace Zurvan.Middleware;

/// <summary>
/// Middleware for logging API requests (API log + Audit log + DB persistence)
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly AppSettings _options;
    private readonly ILogger _apiLogger;
    private readonly ILogger _auditLogger;
    private readonly ServiceCallLogWriter _serviceCallLogWriter;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILoggerFactory factory,
        IOptions<AppSettings> options,
        ServiceCallLogWriter serviceCallLogWriter)
    {
        _next = next;
        _options = options.Value;
        _serviceCallLogWriter = serviceCallLogWriter;

        _apiLogger = factory.CreateLogger("RequestLogger");
        _auditLogger = factory.CreateLogger("AuditLogger");
    }

    public async Task Invoke(HttpContext context, IMD5Hasher md5Hasher)
    {
        var stopwatch = Stopwatch.StartNew();
        Exception? exception = null;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            exception = ex;
            throw;
        }
        finally
        {
            stopwatch.Stop();
            LogRequest(context, stopwatch.ElapsedMilliseconds, exception, md5Hasher);
        }
    }

    /// <summary>
    /// Main logging logic
    /// </summary>
    private void LogRequest(HttpContext context, long elapsedMs, Exception? exception, IMD5Hasher md5Hasher)
    {
        var log = context.Items["ApiLog"] as ApiLogContext;

        var ip = context.GetClientIp();
        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();

        var endpoint = context.Items["Endpoint"] as Operation;
        var service = context.Items["Service"] as Entities.Service;
        var user = context.Items["User"] as User;

        context.Items.TryGetValue("AccessBy", out var tokenType);
        context.Items.TryGetValue("CorrelationId", out var internalCid);
        context.Items.TryGetValue("ExternalCorrelationId", out var externalCid);

        var statusCode = context.Response.StatusCode;
        var outcome = GetOutcome(statusCode, exception);
        
        log.Node = _options.Gateway.NodeName;
        log.Scheme = context.Request.Scheme;
        log.Protocol = context.Request.Protocol;
        log.IP = ip;
        log.User = user?.Name;

        log.Service = service?.Name;
        log.Version = service?.Version;
        log.Endpoint = endpoint?.Path;

        log.TokenType = tokenType.ToSafeLogString();

        log.Method = context.Request.Method;
        log.Outcome = outcome;
        log.Path = context.Request.Path;

        log.StatusCode = statusCode;
        log.ElapsedMs = elapsedMs;

        log.InternalCID = internalCid.ToSafeLogString();
        log.ExternalCID = externalCid.ToSafeLogString();

        log.Forwarded = forwarded;

        // -------------------------
        // API Log (structured)
        // -------------------------

        _apiLogger.LogInformation($"{log.BuildLogJson()}|{log.ComputeHash(md5Hasher)}");

        // -------------------------
        // Audit Log
        // -------------------------
        _auditLogger.LogInformation(
            "{EventType} {Outcome} {Node} {UserId} {User} {AccessBy} {Service} {Version} {Endpoint} {Method} {Path} {Status} {Elapsed}ms {CID} {ExternalCID} {IP} {Forwarded} {Error}",
            "ServiceCall",
            outcome,
            log.Node,
            user?.Id ?? 0,
            user?.Name ?? user?.UserName ?? "anonymous",
            tokenType ?? "-",
            log.Service,
            log.Version,
            log.Endpoint,
            log.Method,
            log.Path,
            statusCode,
            elapsedMs,
            internalCid ?? "-",
            externalCid ?? "-",
            ip,
            forwarded,
            exception?.Message ?? "-"
        );

        // -------------------------
        // Persist to DB (optional)
        // -------------------------

        if (!ServiceCallQuery.ShouldPersistToDatabase(context.Request.Path))
            return;

        _serviceCallLogWriter.TryWrite(new ServiceCallLog
        {
            UserId = user?.Id ?? 0,
            UserName = user?.Name ?? user?.UserName,
            ServiceId = service?.Id,
            ServiceName = service?.Name,
            ServiceVersion = service?.Version,
            OperationId = endpoint?.Id,
            EndpointPath = endpoint?.Path,
            Method = log.Method,
            Path = log.Path,
            StatusCode = statusCode,
            Outcome = outcome,
            ElapsedMs = elapsedMs,
            AccessBy = tokenType?.ToString(),
            CorrelationId = internalCid?.ToString(),
            IpAddress = ip,
            OccurredAt = DateTime.UtcNow
        });
    }

    private static string GetOutcome(int statusCode, Exception? exception)
    {
        if (exception != null || statusCode >= 500)
            return "Fail";

        if (statusCode >= 400)
            return "Fail";

        return "Success";
    }
}