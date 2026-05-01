using EsbOne.Entities;

using Microsoft.EntityFrameworkCore;
using System.Linq;
using EsbOne.Dto.Response;
using EsbOne.Service;
using System.Text.Json;

namespace EsbOne.Middleware
{
    public class CredentialEnrichmentMiddleware
    {
        private readonly RequestDelegate _next;

        public CredentialEnrichmentMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            var service = (Entities.Service?)context.Items["Service"];
            IDictionary<string, string> securityHeader = new Dictionary<string, string>();
            switch (service?.ServiceSecurityScheme?.SecurityScheme.Handler)
            {
                case "ApiKeyHandler":
                    if (service.ServiceSecurityScheme.ConfigJson != null)
                    {
                        Dictionary<string, string>? configDict =
                            JsonSerializer.Deserialize<Dictionary<string, string>>(service.ServiceSecurityScheme
                                .ConfigJson);
                        if (configDict != null)
                            foreach (var item in configDict)
                                securityHeader.Add(item);
                    }

                    //AddHeader();
                    break;
                case "OAuth2Handler":
                    //ParseConfig();
                    //CallService();
                    //AddHeader();
                    break;
                case "BasicHandler":
                    //ParseConfig();
                    //AddHeader();
                    break;
                case "JWTHandler":
                    //ParseConfig();
                    //AddHeader();
                    break;
            }

            context.Items["securityHeader"] = securityHeader;

            await _next(context);
        }
    }
}

