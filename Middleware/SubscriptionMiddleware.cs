using EsbOne.Entities;

using Microsoft.EntityFrameworkCore;
using System.Linq;
using EsbOne.Dto.Response;
using EsbOne.Service;

namespace EsbOne.Middleware
{
    public class SubscriptionMiddleware
    {
        private readonly RequestDelegate _next;

        public SubscriptionMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {

            try
            {
                var user = (User)context.Items["User"]!;
                var service = (Entities.Service?)context.Items["Service"];


                if (service is { RequiresSubscription: true })
                {
                    var userSubscription = user.UserSubscriptions.FirstOrDefault(x =>
                        x.ServiceId == service.Id && x.Active && x.Confirmed && x.ExpireDate > DateTime.Now);

                    if (userSubscription is null)
                    {
                        await context.Response.WriteJsonAsync(
                            403,
                            ApiResponse<object>.Fail(
                                403,
                                "Subscription Not Found",
                                context.TraceIdentifier
                            )
                        );

                        return;
                    }
                }

                context.Items["TargetUrl"] = service.TargetUrl;

                await _next(context);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}

