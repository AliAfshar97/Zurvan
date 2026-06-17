using System.Text.Json;
using Microsoft.Extensions.Options;
using Zurvan.Config;
using Zurvan.Dto.Response;
using Zurvan.Entities;
using Zurvan.Extensions;

namespace Zurvan.Middleware;

public class DynamicProxyMiddleware(
    RequestDelegate next,
    IHttpClientFactory factory,
    IWebHostEnvironment env,
    IOptions<AppSettings> options)
{
    private readonly RequestDelegate _next = next;
    private readonly AppSettings _options = options.Value;
    private readonly HttpClient _httpClient = factory.CreateClient("esb");

    public async Task Invoke(HttpContext context)
    {
        var service = (Entities.Service?)context.Items["Service"];
        var endpoint = (Operation)context.Items["Endpoint"]!;

        var path = string.Join('/',
            context.Request.Path.ToString()
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Skip(2));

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
                if (_options.Gateway.Headers.Request.Allowed.Select(x => x.ToLower()).Contains(header.Key.ToLower()))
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

            //Todo : Test This Section
            //Todo : (Make this Section Configurable Per Api ????)
            if (_options.Gateway.EnableResponseTransformation)
                await context.Response.WriteJsonAsync(
                    200,
                    ApiResponse<object>.Ok(
                        payload,
                        context.Response.StatusCode,
                        context.TraceIdentifier
                    )
                );
            else
                await context.Response.WriteAsJsonAsync(payload);
        }
        catch (Exception e)
        {
            var message = env.IsDevelopment()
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