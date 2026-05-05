using EsbOne.Config;
using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Repository;
using EsbOne.Service;
using EsbOne.Swagger;

using Microsoft.Extensions.Options;
using NSwag;
using NUlid;

namespace EsbOne.Middleware
{
    public class InitiateMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly AppSettings _options;

        public InitiateMiddleware(RequestDelegate next,IOptions<AppSettings> options)
        {
            _next = next;
            _options = options.Value;
        }

        public async Task Invoke(HttpContext context)
        {
            
#if true
            //var url = "https://fakerestapi.azurewebsites.net/swagger/v1/swagger.json";
            //var parsedUrl = new System.UriBuilder(url);
            //var document = await OpenApiDocument.FromUrlAsync(url);

            //foreach (var path in document.Paths)
            //{
            //    foreach (var operation in path.Value)
            //    {
            //        var method = operation.Key.ToString().ToUpper();
            //        var operationDetails = operation.Value;

            //        Console.WriteLine($"Method: {method}");
            //        Console.WriteLine($"Path: {path.Key}");
            //        Console.WriteLine($"Summary: {operationDetails.Summary}");
            //    }
            //}
#endif

#if true


            //var client = new MetadataExchangeClient(new Uri("https://your-url?wsdl"));
            //var metadata = client.GetMetadata();

            //foreach (var section in metadata.MetadataSections)
            //{
            //    Console.WriteLine(section.Metadata);
            //}
#endif


            var incoming = context.Request.Headers[_options.Gateway.Tracing.InternalCorrelationHeader].FirstOrDefault();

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
            context.Response.Headers[_options.Gateway.Tracing.InternalCorrelationHeader] = internalCorrelationId;

            // optional: expose external separately for debugging
            if (!string.IsNullOrEmpty(externalCorrelationId))
            {
                context.Response.Headers[_options.Gateway.Tracing.ExternalCorrelationHeader] = externalCorrelationId;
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