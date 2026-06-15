using Zurvan.Entities;

namespace Zurvan.Audit;

public sealed class AuditUserContext(IHttpContextAccessor httpContextAccessor) : IAuditUserContext
{
    public AuditUserInfo GetCurrent()
    {
        var context = httpContextAccessor.HttpContext;
        if (context is null)
        {
            return new AuditUserInfo { Source = "system" };
        }

        var ip = context.Request.Headers["X-Forwarded-For"]
            .FirstOrDefault()?
            .Split(',')[0]
            .Trim()
            ?? context.Connection.RemoteIpAddress?.ToString();

        context.Items.TryGetValue("CorrelationId", out var correlationId);
        context.Items.TryGetValue("AccessBy", out var accessBy);

        var source = context.Items.TryGetValue("AuditSource", out var auditSource)
            ? auditSource?.ToString()
            : context.Request.Path.StartsWithSegments("/Zurvan") ? "admin" : "esb";

        if (context.Items.TryGetValue("User", out var userObj) && userObj is User user)
        {
            return new AuditUserInfo
            {
                UserId = user.Id,
                UserName = user.Name ?? user.UserName,
                AccessBy = accessBy?.ToString(),
                IpAddress = ip,
                CorrelationId = correlationId?.ToString(),
                Source = source
            };
        }

        if (context.User.Identity is { IsAuthenticated: true })
        {
            var idClaim = context.User.Claims.FirstOrDefault(c => c.Type == "id")?.Value;
            var nameClaim = context.User.Claims.FirstOrDefault(c => c.Type == "name" || c.Type == "sub")?.Value;

            return new AuditUserInfo
            {
                UserId = int.TryParse(idClaim, out var id) ? id : null,
                UserName = nameClaim,
                AccessBy = "Bearer",
                IpAddress = ip,
                CorrelationId = correlationId?.ToString(),
                Source = source
            };
        }

        return new AuditUserInfo
        {
            UserName = "anonymous",
            IpAddress = ip,
            CorrelationId = correlationId?.ToString(),
            Source = source
        };
    }
}
