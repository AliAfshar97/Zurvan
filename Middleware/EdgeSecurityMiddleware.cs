using Zurvan.Service;

namespace Zurvan.Middleware
{
    public class EdgeSecurityMiddleware(RequestDelegate next)
    {
        public async Task Invoke(HttpContext context, UserService userService)
        {
            //Phase 1: Anonymous Security(قبل از Auth)
            //IP Filtering
            //Rate Limiting(per IP / per API key / per client)
            //DDoS protection
            //Geo - blocking
            //request size validation
            //WAF rules

            //Phase 2: Auth - aware Security(بعد از Auth)
            //user anomaly detection
            //per - user rate limit
            //token abuse detection

            //EdgeSecurityMiddleware
            //├── PreAuthChecks
            //└── PostAuthChecks

            //1.Early reject(قبل از auth)
            //IP ban
            //rate limit
            //request size
            //2.Post - auth anomaly(بعد از auth)
            //user abuse detection
            //    token replay detection

            await next(context);
        }
    }
}
