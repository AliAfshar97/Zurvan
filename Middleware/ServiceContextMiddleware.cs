using Zorvan.Dto.Response;
using Zorvan.Extensions;
using Zorvan.Service;

namespace Zorvan.Middleware;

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


            var normalizePath = RemoveFirstTwoSegments(path.ToLower());
            
            var endpoint = service.Operations.FirstOrDefault(x =>
                IsPathMatch(normalizePath, x.Path) &&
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
    public string NormalizePath(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            return fullPath;

        var segments = fullPath
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .ToList();

        // پیدا کردن شروع از api
        var apiIndex = segments.FindIndex(x =>
            x.Equals("api", StringComparison.OrdinalIgnoreCase));

        if (apiIndex == -1)
            return "/" + string.Join("/", segments); // fallback

        var resultSegments = segments.Skip(apiIndex).ToList();

        // حذف مقدار path param (آخرین سگمنت اگر عدد یا guid بود)
        if (resultSegments.Count > 0)
        {
            var last = resultSegments.Last();

            if (int.TryParse(last, out _) || Guid.TryParse(last, out _))
            {
                resultSegments.RemoveAt(resultSegments.Count - 1);
            }
        }

        // خروجی با اسلش اول
        return "/" + string.Join("/", resultSegments);
    }
    public string RemoveFirstTwoSegments(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        var segments = path
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Skip(2); // حذف دو بخش اول

        return "/" + string.Join("/", segments);
    }

    public bool IsPathMatch(string requestPath, string template)
    {
        var reqSegments = requestPath
            .Trim('/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        var tplSegments = template
            .Trim('/')
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (reqSegments.Length != tplSegments.Length)
            return false;

        for (int i = 0; i < reqSegments.Length; i++)
        {
            var req = reqSegments[i];
            var tpl = tplSegments[i];

            // اگر template پارامتری بود → رد شو
            if (tpl.StartsWith("{") && tpl.EndsWith("}"))
                continue;

            if (!req.Equals(tpl, StringComparison.OrdinalIgnoreCase))
                return false;
        }

        return true;
    }
}