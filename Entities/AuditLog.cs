namespace Zurvan.Entities;

public class AuditLog
{
    public long Id { get; set; }

    public string EntityType { get; set; } = null!;
    public string EntityId { get; set; } = null!;
    public string Action { get; set; } = null!;

    public int? UserId { get; set; }
    public string? UserName { get; set; }
    public string? AccessBy { get; set; }

    public string? Changes { get; set; }

    public DateTime OccurredAt { get; set; }
    public string? IpAddress { get; set; }
    public string? CorrelationId { get; set; }
    public string? Source { get; set; }
}
