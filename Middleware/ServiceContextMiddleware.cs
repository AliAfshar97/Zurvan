using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Service;

using Microsoft.EntityFrameworkCore;

public class ServiceContextMiddleware
{
    private readonly RequestDelegate _next;

    public ServiceContextMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext context, ServiceContextService serviceContextService)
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

            var service = await serviceContextService.GetServiceByServiceName(serviceName, version);

            if (service is null)
            {
                await context.Response.WriteJsonAsync(
                    404,
                    ApiResponse<object>.Fail(
                        404,
                        "Service Not Found"
                    //context.TraceIdentifier
                    )
                );

                return;
            }

            var endpoint = service.Endpoints.FirstOrDefault(x =>
                path.ToLower().Contains(x.Path.ToLower()) &&
                x.HttpMethod.Equals(context.Request.Method, StringComparison.OrdinalIgnoreCase));

            if (endpoint is null)
            {
                await context.Response.WriteJsonAsync(
                    404,
                    ApiResponse<object>.Fail(
                        404,
                        "Endpoint Not Found",
                        context.TraceIdentifier
                    )
                );

                return;
            }

            context.Items["Endpoint"] = endpoint;
            context.Items["Service"] = service;
            context.Items["ServiceName"] = serviceName;
            context.Items["Version"] = version;
            

            // باقی مسیر برای proxy
            context.Items["RemainingPath"] =
                "/" + string.Join("/", segments.Skip(2));
        }
        else
        {
            await context.Response.WriteJsonAsync(
                404,
                ApiResponse<object>.Fail(
                    404,
                    "Invalid Service Address"
                //context.TraceIdentifier
                )
            );

            return;
        }

        await _next(context);
    }
}