using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Text.Json;
using Zurvan.Config;
using Zurvan.Context;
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


        var logContext = context.Items["ApiLog"] as ApiLogContext;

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
                    targetRequest.Headers.TryAddWithoutValidation(item.Key, item.Value);

            if (endpoint.Headers is not null)
                foreach (var header in endpoint.Headers)
                    targetRequest.Content?.Headers.TryAddWithoutValidation(header.Name, header.Value);




            logContext.RequestOutTime = DateTime.UtcNow;
            logContext.TargetUrl = targetUrl;


            int timeoutValue = endpoint.Timeout == 0 ? _options.Gateway.Timeout : endpoint.Timeout;
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutValue));

            var response = await _httpClient.SendAsync(targetRequest, cts.Token);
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
                payload = JsonDocument.Parse(content);
            else
                payload = content;


            logContext.ResponseInTime = DateTime.UtcNow;
            logContext.StatusCode = (int)response.StatusCode;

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
            logContext.RequestOutTime = DateTime.UtcNow;
        }
        catch (TaskCanceledException e)
        {
            var message = env.IsDevelopment() ? e.ToString() : "Error occurred while forwarding the request to the backend service.";
            await context.Response.WriteJsonAsync(
                504,
                ApiResponse<object>.Fail(
                    504,
                    message,
                    context.TraceIdentifier
                )
            );
        }
        catch (Exception e)
        {
            var message = env.IsDevelopment()
                ? e.ToString()
                : "Error occurred while forwarding the request to the backend service.";

            await context.Response.WriteJsonAsync(
                503,
                ApiResponse<object>.Fail(
                    503,
                    message,
                    context.TraceIdentifier
                )
            );
        }

        await next(context);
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