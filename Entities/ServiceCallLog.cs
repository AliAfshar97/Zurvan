namespace Zurvan.Entities;

public class ServiceCallLog
{
    public long Id { get; set; }

    public int UserId { get; set; }
    public string? UserName { get; set; }
    public int? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? ServiceVersion { get; set; }
    public int? OperationId { get; set; }
    public string? EndpointPath { get; set; }

    public string Method { get; set; } = null!;
    public string Path { get; set; } = null!;
    public int StatusCode { get; set; }
    public string Outcome { get; set; } = null!;
    public long ElapsedMs { get; set; }
    public string? AccessBy { get; set; }
    public string? CorrelationId { get; set; }
    public string? IpAddress { get; set; }

    public DateTime OccurredAt { get; set; }
}
