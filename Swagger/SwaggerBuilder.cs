using Microsoft.OpenApi.Models;
using Newtonsoft.Json;
using Zurvan.Service;

namespace Zurvan.Swagger
{
    public class SwaggerBuilder(ServiceContextService serviceContextService)
    {
        public async Task<OpenApiDocument> BuildOpenApi()
        {
            var doc = new OpenApiDocument
            {
                Info = new OpenApiInfo
                {
                    Title = "Zurvan Dynamic APIs",
                    Version = "v1.8",
                    Description = "Dynamically generated Swagger for Zurvan services"
                },
                Paths = new OpenApiPaths(),
                Components = new OpenApiComponents()
            };

            var services = await serviceContextService.GetServices();

            var securityRequirement = new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    new List<string>()
                }
            };
            foreach (var service in services)
            {
                if (!service.IsActive || !service.Visible)
                    continue;
                foreach (var endpoint in service.Operations)
                {
                    //Todo : Make ir Better
                    var pathKey = NormalizePath(service.Name + "/" + service.Version + endpoint.Path);

                    //foreach (var parameter in endpoint.Parameters)
                    //{
                    //    if (parameter.In.ToLower() == "path") ;
                    //    pathKey += @"/{x}".Replace("x", parameter.Name);
                    //}

                    // اگر path وجود نداشت بساز
                    if (!doc.Paths.ContainsKey(pathKey))
                    {
                        doc.Paths[pathKey] = new OpenApiPathItem();
                    }

                    var operation = new OpenApiOperation
                    {
                        Security = new List<OpenApiSecurityRequirement>
                        {
                            securityRequirement
                        },
                        Summary = endpoint.Summary ?? service.Name,
                        Description = endpoint.Description ?? $"Endpoint for {service.Name}",

                        Tags = new List<OpenApiTag>
                        {
                            new OpenApiTag { Name = service.Name }
                        },

                        Responses = new OpenApiResponses
                        {
                            ["200"] = new OpenApiResponse
                            {
                                Description = "Success"
                            },
                            ["500"] = new OpenApiResponse
                            {
                                Description = "Internal Server Error"
                            }
                        }
                    };

                    // 🔹 Parameters (Query / Path)
                    if (endpoint.Parameters.Any())
                    {
                        operation.Parameters = endpoint.Parameters.Select(p => new OpenApiParameter
                        {
                            Name = p.Name,
                            In = MapParameterLocation(p.In),
                            Required = p.Required,
                            Description = p.Description,
                            Schema = new OpenApiSchema
                            {
                                Type = p.Type?.ToLower(),
                                Format = p.Format // فعلاً ساده
                            }
                        }).ToList();
                    }

                    // 🔹 Request Body (برای POST/PUT)
                    if (!string.IsNullOrEmpty(endpoint.RequestBody))
                    {
                        try
                        {
                            var body = JsonConvert.DeserializeObject<RequestBodyDefinition>(endpoint.RequestBody);

                            var schema = MapToOpenApiSchema(body.Schema);

                            operation.RequestBody = new OpenApiRequestBody
                            {
                                Required = body.Required,
                                Content = new Dictionary<string, OpenApiMediaType>
                                {
                                    [body.ContentType] = new OpenApiMediaType
                                    {
                                        Schema = schema
                                    }
                                }
                            };
                        }
                        catch (Exception ex)
                        {

                            throw;
                        }
                        
                    }

                    var method = MapToOperationType(endpoint.HttpMethod);

                    // جلوگیری از overwrite ناخواسته
                    if (!doc.Paths[pathKey].Operations.ContainsKey(method))
                    {
                        doc.Paths[pathKey].Operations.Add(method, operation);
                    }
                }
            }

            doc.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter JWT token"
            };



            return doc;
        }

        private OpenApiSchema MapToOpenApiSchema(SchemaNode node)
        {
            if (node == null)
                return null;

            var schema = new OpenApiSchema
            {
                Type = node.Type,
                Format = node.Format,
                Properties = node.Properties?
                    .ToDictionary(
                        p => p.Key,
                        p => MapToOpenApiSchema(p.Value))
            };

            return schema;
        }

        // -----------------------------
        // Helpers
        // -----------------------------

        private static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return "/unknown";

            if (!path.StartsWith("/"))
                path = "/" + path;

            return path.ToLower();
        }

        private static OperationType MapToOperationType(string method)
        {
            return method?.ToUpper() switch
            {
                "GET" => OperationType.Get,
                "POST" => OperationType.Post,
                "PUT" => OperationType.Put,
                "DELETE" => OperationType.Delete,
                "PATCH" => OperationType.Patch,
                _ => throw new NotSupportedException($"HTTP method '{method}' is not supported")
            };
        }

        private static ParameterLocation MapParameterLocation(string location)
        {
            return location?.ToLower() switch
            {
                "query" => ParameterLocation.Query,
                "path" => ParameterLocation.Path,
                "header" => ParameterLocation.Header,
                _ => ParameterLocation.Query
            };
        }

        private static bool HasRequestBody(string method)
        {
            var m = method?.ToUpper();
            return m == "POST" || m == "PUT" || m == "PATCH";
        }
    }
}