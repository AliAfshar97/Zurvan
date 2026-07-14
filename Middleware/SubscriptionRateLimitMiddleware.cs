using StackExchange.Redis;
using Zurvan.Dto.Response;
using Zurvan.Entities;
using Zurvan.Extensions;

public class SubscriptionRateLimitMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IDatabase _redis;

    public SubscriptionRateLimitMiddleware(RequestDelegate next, IConnectionMultiplexer redis)
    {
        _next = next;
        _redis = redis.GetDatabase();
    }

    public async Task Invoke(HttpContext context)
    {
        var userSubscriptions = (List<UserSubscription>?)context.Items["UserSubscriptions"]!;
        var rateLimitExceeded = true;
        // TODO: Evaluate whether allowing reset of an individual user's subscription counter is a valid business requirement
        foreach (var userSubscription in userSubscriptions)
        {
            var key = $"sub:{userSubscription.Id}:user:{userSubscription.UserId}";
            var count = await _redis.StringIncrementAsync(key);
            if (count == 1)
                await _redis.KeyExpireAsync(key, userSubscription.ExpireDate);

            if (count <= userSubscription.SubscriptionSchema.Count)
            {
                context.Items["CurrentUserSubscription"] = userSubscription;
                rateLimitExceeded = false;
            }
        }

        if (rateLimitExceeded)
        {
            await context.Response.WriteJsonAsync(
                    429,
                    ApiResponse<object>.Fail(
                        429,
                        "Rate limit exceeded",
                        context.TraceIdentifier
                    )
                );
            return;
        }

        await _next(context);
    }
}