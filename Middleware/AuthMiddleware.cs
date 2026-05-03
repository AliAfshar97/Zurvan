using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Repository;
using EsbOne.Service;
using NUlid;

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
            var correlationId = Ulid.NewUlid().ToString();

            User? user = null;
            if (context.User.Identity is { IsAuthenticated: true })
            {
                var userid = int.Parse(context.User.Claims.First(x => x.Type == "id").Value);
                user = await userService.GetUserById(userid);
                context.Items["AccessBy"] = "Bearer";
            }
            else if (context.Request.Headers.TryGetValue("X-API-KEY", out var key))
            {
                user = await userService.GetUserByApiKey(key);
                context.Items["AccessBy"] = "ApiKey";
            }
                


            if (user is null)
            {
                await context.Response.WriteJsonAsync(
                    401,
                    ApiResponse<object>.Fail(
                        401,
                        "Unauthorized Request",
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
