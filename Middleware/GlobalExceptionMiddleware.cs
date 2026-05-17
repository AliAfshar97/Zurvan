using Zorvan.Dto.Response;
using Zorvan.Extensions;

namespace Zorvan.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        IWebHostEnvironment env,
        ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _env = env;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Unhandled Exception. TraceId: {TraceId}", context.TraceIdentifier);

            await HandleExceptionAsync(context, e);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception e)
    {
        var statusCode = MapStatusCode(e);

        var message = _env.IsDevelopment()
            ? e.ToString()
            : "Error occurred while forwarding the request to the backend service.";

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        await context.Response.WriteJsonAsync(
            statusCode,
            ApiResponse<object>.Fail(
                statusCode,
                message,
                context.TraceIdentifier
            )
        );
    }

    private int MapStatusCode(Exception e)
    {
        return e switch
        {
            TimeoutException => StatusCodes.Status504GatewayTimeout,
            HttpRequestException => StatusCodes.Status502BadGateway,
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status500InternalServerError
        };
    }
}