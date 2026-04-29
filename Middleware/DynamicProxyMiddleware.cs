using System.Net;
using System.Text.Json;

using EsbOne.Config;
using EsbOne.Dto.Response;
using EsbOne.Entities;

using Microsoft.Extensions.Options;

public class DynamicProxyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IWebHostEnvironment _env;
    private readonly AppSettings _options;
    private readonly HttpClient _httpClient;

    public DynamicProxyMiddleware(RequestDelegate next, IHttpClientFactory factory, IWebHostEnvironment env, IOptions<AppSettings> options)
    {
        _next = next;
        _env = env;
        _options = options.Value;
        _httpClient = factory.CreateClient("esb");
    }

    public async Task Invoke(HttpContext context)
    {
        var service = (Service?)context.Items["Service"];

        if (service == null)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("Service not resolved");
            return;
        }

        var path = string.Join('/',
            context.Request.Path.ToString()
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Skip(2));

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

        // 🔥 استاندارد URL سازی
        var targetUrl = BuildUrl(service.TargetUrl, path, context.Request.QueryString);

        var targetRequest = new HttpRequestMessage(
            new HttpMethod(context.Request.Method),
            targetUrl
        );



        // 🔥 forward body (مهم)
        if (context.Request.ContentLength > 0)
        {
            context.Request.EnableBuffering();

            var stream = new MemoryStream();
            await context.Request.Body.CopyToAsync(stream);
            stream.Position = 0;

            targetRequest.Content = new StreamContent(stream);

            foreach (var header in context.Request.Headers)
            {
                if (_options.Gateway.Headers.Request.Allowed.Select(x=>x.ToLower()).Contains(header.Key.ToLower()))
                    if (!targetRequest.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray()))
                    {
                        targetRequest.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
                    }
            }

            context.Request.Body.Position = 0;
        }

        try
        {
            var securityHeaders = (IDictionary<string, string>?)context.Items["securityHeader"];
            if (securityHeaders is not null)
                foreach (var item in securityHeaders)
                    targetRequest.Headers.Add(item.Key, item.Value);

            if (endpoint.Headers is not null)
                foreach (var header in endpoint.Headers)
                    targetRequest.Content?.Headers.TryAddWithoutValidation(header.Name, header.Value);


            var response = await _httpClient.SendAsync(targetRequest);
            context.Response.StatusCode = (int)response.StatusCode;

            if (response.Content.Headers.ContentType != null)
            {
                context.Response.ContentType =
                    response.Content.Headers.ContentType.ToString();
            }

            foreach (var blockedHeader in _options.Gateway.Headers.Response.Blocked)
                response.Headers.Remove(blockedHeader);
            
            


            var content = await response.Content.ReadAsStringAsync();

            object? payload;

            if (response.Content.Headers.ContentType?.MediaType?.Contains("json") == true)
            {
                payload = JsonDocument.Parse(content);
            }
            else
            {
                payload = content; // 🔥 fallback
            }

            await context.Response.WriteJsonAsync(
                200,
                ApiResponse<object>.Ok(
                    payload,
                    context.Response.StatusCode,
                    context.TraceIdentifier
                )
            );
            //await context.Response.WriteAsync(content);
        }
        catch (Exception e)
        {
            var message = _env.IsDevelopment()
                ? e.ToString() // 🔥 کل خطا
                : "Error occurred while forwarding the request to the backend service.";

            await context.Response.WriteJsonAsync(
                500,
                ApiResponse<object>.Fail(
                    500,
                    message,
                    context.TraceIdentifier
                )
            );
        }
    }

    private string BuildUrl(string baseUrl, string path, QueryString query)
    {
        var baseUri = new Uri(baseUrl);

        var cleanPath = path.StartsWith("/")
            ? path
            : "/" + path;

        var builder = new UriBuilder(baseUri)
        {
            Path = CombinePaths(baseUri.AbsolutePath, cleanPath),
            Query = query.HasValue ? query.Value.TrimStart('?') : ""
        };

        return builder.Uri.ToString();
    }

    private string CombinePaths(string basePath, string path)
    {
        return $"{basePath.TrimEnd('/')}/{path.TrimStart('/')}";
    }
}