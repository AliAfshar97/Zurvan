using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Repository;
using EsbOne.Service;
using NUlid;

namespace EsbOne.Middleware
{
    public class InitiateMiddleware
    {
        private readonly RequestDelegate _next;

        public InitiateMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            var incoming = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();

            // external (untrusted user-provided correlation)
            var externalCorrelationId = IsValidCorrelationId(incoming)
                ? NormalizeCorrelationId(incoming!)
                : null;

            // internal (system-owned correlation - always unique)
            var internalCorrelationId = Ulid.NewUlid().ToString();

            // store both
            context.Items["CorrelationId"] = internalCorrelationId;
            context.Items["ExternalCorrelationId"] = externalCorrelationId;

            // response always uses internal (source of truth)
            context.Response.Headers["X-Correlation-Id"] = internalCorrelationId;

            // optional: expose external separately for debugging
            if (!string.IsNullOrEmpty(externalCorrelationId))
            {
                context.Response.Headers["X-External-Correlation-Id"] = externalCorrelationId;
            }

            await _next(context);
        }

        private bool IsValidCorrelationId(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return false;

            value = value.Trim();

            return Ulid.TryParse(value, out _);
        }

        private string NormalizeCorrelationId(string value)
        {
            return value.Trim();
        }
    }
}