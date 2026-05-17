namespace Zurvan.Dto.Response;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int Code { get; set; } = default!;
    public string Message { get; set; } = default!;
    //public string? TraceId { get; set; }
    public T? Payload { get; set; }

    public static ApiResponse<T> Fail(int code, string message, string? traceId = null)
        => new()
        {
            Success = false,
            Code = code,
            Message = message,
            //TraceId = traceId
        };

    public static ApiResponse<T> Ok(T payload, int code, string? traceId = null)
        => new()
        {
            Success = true,
            Code = code,
            Payload = payload,
            //TraceId = traceId
        };
}