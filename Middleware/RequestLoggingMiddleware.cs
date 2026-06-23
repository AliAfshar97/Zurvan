using System.Diagnostics;
using Microsoft.Extensions.Options;
using Zurvan.Config;
using Zurvan.Entities;
using Zurvan.Service;

namespace Zurvan.Middleware;

public class RequestLoggingMiddleware(
    RequestDelegate next,
    ILoggerFactory factory,
    IOptions<AppSettings> options,
    ServiceCallLogWriter serviceCallLogWriter)
{
    private readonly AppSettings _options = options.Value;
    private readonly ILogger _apiLogger = factory.CreateLogger("RequestLogger");
    private readonly ILogger _auditLogger = factory.CreateLogger("AuditLogger");

    public async Task Invoke(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        Exception? exception = null;

        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            exception = ex;
            throw;
        }
        finally
        {
            sw.Stop();
            LogRequest(context, sw.ElapsedMilliseconds, exception);
        }
    }

    private void LogRequest(HttpContext context, long elapsedMs, Exception? exception)
    {
        var ip = context.Request.Headers["X-Forwarded-For"]
            .FirstOrDefault()?
            .Split(',')[0]
            .Trim()
            ?? context.Connection.RemoteIpAddress?.ToString()
            ?? "unknown";

        var forwarded = context.Request.Headers["X-Forwarded-For"].FirstOrDefault() ?? "-";

        var endpoint = context.Items.TryGetValue("Endpoint", out var ep)
            ? ep as Operation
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

        var statusCode = context.Response.StatusCode;
        var outcome = exception is not null || statusCode >= 500
            ? "Fail"
            : statusCode >= 400
                ? "Fail"
                : "Success";

        // TODO: Log the user's subscription ID and subscription scheme for auditing and traceability
        // TODO: Optionally log request and response payloads along with content type for debugging and tracing purposes
        // TODO: Enrich logs with Nginx TLS offloading metadata (real IP headers, node identity, startup timestamp) for distributed tracing and observability
        // TODO: Log OAuth client ID for authentication tracing and audit purposes (ensure OAuth 2.0 compatibility)
        if (statusCode == 401)
        {
            _apiLogger.LogWarning(
                "{node} {scheme} {Protocol} {IP} {Method} {Path} {Status} {Elapsed}ms {Forwarded}",
                _options.Gateway.NodeName,
                context.Request.Scheme,
                context.Request.Protocol,
                ip,
                context.Request.Method,
                context.Request.Path,
                statusCode,
                elapsedMs,
                forwarded
            );
        }
        else
        {
            _apiLogger.LogInformation(
                "{node} {scheme} {Protocol} {IP} {User} {Service} {version} {Endpoint} {AccessBy} {Method} {Path} {Status} {Elapsed}ms {CID} {ExternalCID} {Forwarded}",
                _options.Gateway.NodeName,
                context.Request.Scheme,
                context.Request.Protocol,
                ip,
                user?.Name ?? "-",
                service?.Name ?? "-",
                service?.Version ?? "-",
                endpoint?.Path ?? "-",
                accessBy,
                context.Request.Method,
                context.Request.Path,
                statusCode,
                elapsedMs,
                internalCid ?? "-",
                externalCid ?? "-",
                forwarded
            );
        }

        _auditLogger.LogInformation(
            "{EventType} {Outcome} {node} {UserId} {User} {AccessBy} {Service} {ServiceVersion} {Endpoint} {Method} {Path} {Status} {Elapsed}ms {CID} {ExternalCID} {IP} {Forwarded} {Error}",
            "ServiceCall",
            outcome,
            _options.Gateway.NodeName,
            user?.Id ?? 0,
            user?.Name ?? user?.UserName ?? "anonymous",
            accessBy ?? "-",
            service?.Name ?? "-",
            service?.Version ?? "-",
            endpoint?.Path ?? "-",
            context.Request.Method,
            context.Request.Path,
            statusCode,
            elapsedMs,
            internalCid ?? "-",
            externalCid ?? "-",
            ip,
            forwarded,
            exception?.Message ?? "-"
        );

        if (!ServiceCallQuery.ShouldPersistToDatabase(context.Request.Path))
            return;

        serviceCallLogWriter.TryWrite(new ServiceCallLog
        {
            UserId = user?.Id ?? 0,
            UserName = user?.Name ?? user?.UserName,
            ServiceId = service?.Id,
            ServiceName = service?.Name,
            ServiceVersion = service?.Version,
            OperationId = endpoint?.Id,
            EndpointPath = endpoint?.Path,
            Method = context.Request.Method,
            Path = context.Request.Path,
            StatusCode = statusCode,
            Outcome = outcome,
            ElapsedMs = elapsedMs,
            AccessBy = accessBy?.ToString(),
            CorrelationId = internalCid?.ToString(),
            IpAddress = ip,
            OccurredAt = DateTime.UtcNow
        });
    }
}
