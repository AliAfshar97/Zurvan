namespace Zurvan.Middleware;

public class AdminAuditMiddleware(RequestDelegate next)
{
    public async Task Invoke(HttpContext context)
    {
        context.Items["AuditSource"] = "admin";
        await next(context);
    }
}
