using Zurvan.Dto.Response;
using Zurvan.Entities;
using Zurvan.Extensions;

namespace Zurvan.Middleware
{
    public class SubscriptionMiddleware(RequestDelegate next)
    {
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
                    context.Items["UserSubscription"] = userSubscription;
                }

                context.Items["TargetUrl"] = service.TargetUrl;
                

                await next(context);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }
    }
}

