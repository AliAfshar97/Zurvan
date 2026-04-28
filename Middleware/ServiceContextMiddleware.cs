using EsbOne.Dto.Response;
using EsbOne.Entities;
using Microsoft.EntityFrameworkCore;

public class ServiceContextMiddleware
{
    private readonly RequestDelegate _next;

    public ServiceContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context,EsbDbContext dbContext)
    {
        var path = context.Request.Path.Value?.Trim('/');

        if (string.IsNullOrEmpty(path))
        {
            await _next(context);
            return;
        }

        var segments = path.Split('/');

        if (segments.Length >= 2)
        {
            var serviceName = segments[0];
            var version = segments[1];

            var service =  dbContext.Services.Include(x=>x.Endpoints).FirstOrDefault(x =>
                x.Name.ToLower() == serviceName.ToLower() && x.Version.ToLower() == version);

            if (service is null)
            {
                await context.Response.WriteJsonAsync(
                    404,
                    ApiResponse<object>.Fail(
                        404,
                        "Service Not Found",
                        context.TraceIdentifier
                    )
                );
                
                return;
            }

            context.Items["ServiceName"] = serviceName;
            context.Items["Version"] = version;
            context.Items["Service"] = service;

            // باقی مسیر برای proxy
                context.Items["RemainingPath"] =
                    "/" + string.Join("/", segments.Skip(2));
        }

        await _next(context);
    }
}