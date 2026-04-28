using EsbOne.Dto.Response;
using EsbOne.Repository;

namespace EsbOne.Middleware
{
    public class AuthMiddleware
    {
        private readonly RequestDelegate _next;

        public AuthMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, EsbDbContext db)
        {
            var usr = context.User;
            var claim = context.User.Claims;

            if (!context.Request.Headers.TryGetValue("X-API-KEY", out var key))
            {
                await context.Response.WriteJsonAsync(
                    401,
                    ApiResponse<object>.Fail(
                        401,
                        "API Key Missing",
                        context.TraceIdentifier
                    )
                );
                return;
            }

            var apiKey = db.ApiKeys
                .FirstOrDefault(x => x.Key == key.ToString() && x.IsActive);

            if (apiKey == null)
            {
                await context.Response.WriteJsonAsync(
                    403,
                    ApiResponse<object>.Fail(
                        403,
                        "API Key is Invalid",
                        context.TraceIdentifier
                    )
                );
                return;
            }

            context.Items["UserId"] = apiKey.UserId;

            await _next(context);
        }
    }
}
