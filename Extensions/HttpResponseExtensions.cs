using System.Text.Json;
using Zurvan.Dto.Response;

namespace Zurvan.Extensions;

public static class HttpResponseExtensions
{
    public static async Task WriteJsonAsync<T>(
        this HttpResponse response,
        int statusCode,
        ApiResponse<T> body)
    {
        response.StatusCode = statusCode;
        response.ContentType = "application/json";

        var json = JsonSerializer.Serialize(body);

        await response.WriteAsync(json);
    }
}
