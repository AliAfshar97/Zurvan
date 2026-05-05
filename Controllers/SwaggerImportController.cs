using EsbOne.Dto.Request;
using EsbOne.Dto.Response;
using EsbOne.Entities;
using EsbOne.Service;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;
using NSwag;
using System.Net.Http;
using Microsoft.AspNetCore.Mvc;

using Polly;


[ApiController]
[Route("zorvan/swagger-import")]
public class SwaggerImportController : ControllerBase
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ServiceContextService _serviceContextService;
    private readonly TokenService _tokenService;

    public SwaggerImportController(ServiceContextService serviceContextService)
    {
        _serviceContextService = serviceContextService;

    }

    [HttpPost("SwaggerJsonPath")]
    public async Task<IActionResult> SwaggerJsonPath([FromBody] SwaggerImportRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new
            {
                error = "invalid_request",
                error_description = "Url is required"
            });
        }

        // 2. parse openapi

        var parsedUrl = new System.UriBuilder(request.Url);
        //var document = await NSwag.OpenApiDocument.FromUrlAsync(request.Url);
        var document =
            await NSwag.OpenApiDocument.FromJsonAsync(
                System.IO.File.ReadAllText("C:\\Users\\a.sharafi\\Desktop\\swagger.json"));

        foreach (var path in document.Paths)
        {
            foreach (var operation in path.Value)
            {
                var method = operation.Key.ToString().ToUpper();
                var operationDetails = operation.Value;

                Console.WriteLine($"Method: {method}");
                Console.WriteLine($"Path: {path.Key}");
                Console.WriteLine($"Summary: {operationDetails.Summary}");
            }
        }



        // 🔥 Create Service
        var service = new Service
        {
            Name = request.Name,
            Version = request.Version,
            DisplayName = document.Info?.Title ?? request.Name,
            TargetUrl = $"{parsedUrl.Scheme}://{parsedUrl.Host}:{parsedUrl.Port}",
            RequiresSubscription = true,
            IsActive = true,
            Visible = true,
            Operations = new List<Operation>()
        };

        // 🔥 Loop Paths
        foreach (var path in document.Paths)
        {
            foreach (var operationKvp in path.Value)
            {
                var method = operationKvp.Key.ToString().ToUpper();
                var operation = operationKvp.Value;

                var op = new Operation
                {
                    Path = path.Key,
                    HttpMethod = method,
                    Summary = operation.Summary,
                    
                    //OperationId = operation.OperationId,
                    Parameters = new List<OperationParameter>(),
                    //Responses = new List<OperationResponse>()
                };

                // =========================
                // ✅ Parameters
                // =========================
                foreach (var parameter in operation.Parameters)
                {
                    if (parameter.Kind == OpenApiParameterKind.Body ||
                        parameter.Kind == OpenApiParameterKind.FormData
                       )
                    {

                    }
                    else if (parameter.Kind == OpenApiParameterKind.Path ||
                             parameter.Kind == OpenApiParameterKind.Query
                            )
                    {
                        op.Parameters.Add(new OperationParameter
                        {
                            Name = parameter.Name,
                            Description = parameter.Description,
                            In = parameter.Kind.ToString(),
                            Required = parameter.IsRequired,
                            Type = parameter.Schema?.Type.ToString(),
                            Format = parameter.Schema?.Format,
                            DefaultValue = parameter.Schema?.Default?.ToString()
                        });

                    }

                }

                // =========================
                // ✅ Request Body
                // =========================
                if (operation.RequestBody != null)
                {
                    foreach (var content in operation.RequestBody.Content)
                    {
                        if (content.Key == "application/json")
                        {
                            var schema = content.Value.Schema;

                            //op.RequestBodyType = schema?.Type;
                            //op.RequestBodySchema = ExtractSchema(schema);
                        }
                    }
                }

                // =========================
                // ✅ Responses
                // =========================
                foreach (var responseKvp in operation.Responses)
                {
                    var responseCode = responseKvp.Key;
                    var responseVal = responseKvp.Value;

                    //var resp = new OperationResponse
                    //{
                    //    StatusCode = responseCode,
                    //    Description = responseVal.Description
                    //};

                    //if (responseVal.Content.ContainsKey("application/json"))
                    //{
                    //    var schema = responseVal.Content["application/json"].Schema;
                    //    resp.Schema = ExtractSchema(schema);
                    //}

                    //op.Responses.Add(resp);
                }

                // =========================
                // ✅ Security
                // =========================
                //op.RequiresAuth = operation.Security?.Count > 0;

                // 🔥 ADD operation
                service.Operations.Add(op);
            }
        }
        var result = await _serviceContextService.AddService(service);
        return Ok();
    }
}

    