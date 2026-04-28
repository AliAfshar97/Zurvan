using EsbOne.Entities;

using Microsoft.EntityFrameworkCore;
using System.Linq;
using EsbOne.Dto.Response;

namespace EsbOne.Middleware
{
    public class SubscriptionMiddleware
    {
        private readonly RequestDelegate _next;

        public SubscriptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, EsbDbContext db)
        {

            var userId = (int?)context.Items["UserId"];
            var service = (Entities.Service?)context.Items["Service"];

            if (service!.RequiresSubscription)
            {
                var hasAccess = db.Subscriptions.Any(s =>
                    s.UserId == userId &&
                    s.ServiceId == service.Id &&
                    s.IsActive);

                if (!hasAccess)
                {
                    await context.Response.WriteJsonAsync(
                        403,
                        ApiResponse<object>.Fail(
                            403,
                            "Service Not Found",
                            context.TraceIdentifier
                        )
                    );

                    return;
                }
            }

            context.Items["TargetUrl"] = service.TargetUrl;

            await _next(context);
        }
    }
}

