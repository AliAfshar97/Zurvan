using EsbOne.Dto.Response;
using EsbOne.Repository;
using EsbOne.Service;

namespace EsbOne.Middleware
{
    public class AuthMiddleware
    {
        private readonly RequestDelegate _next;

        public AuthMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, UserService userService)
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

            var user = await userService.GetUserByApiKey(key);

            if (user is null)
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

            context.Items["User"] = user;

            await _next(context);
        }
    }
}
