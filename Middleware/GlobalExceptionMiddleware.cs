
using Zurvan.Dto.Response;
using Zurvan.Extensions;

namespace Zurvan.Middleware;

public class GlobalExceptionMiddleware(
    RequestDelegate next,
    IWebHostEnvironment env,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var logContext = new ApiLogContext
        {
            RequestInTime = DateTime.UtcNow
        };

        context.Items["ApiLog"] = logContext;

        try
        {
            await next(context);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Unhandled Exception. TraceId: {TraceId}", context.TraceIdentifier);

            await HandleExceptionAsync(context, e);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception e)
    {
        var statusCode = MapStatusCode(e);

        var message = env.IsDevelopment()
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