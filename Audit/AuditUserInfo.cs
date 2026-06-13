namespace Zurvan.Audit;

public sealed class AuditUserInfo
{
    public int? UserId { get; init; }
    public string? UserName { get; init; }
    public string? AccessBy { get; init; }
    public string? IpAddress { get; init; }
    public string? CorrelationId { get; init; }
    public string? Source { get; init; }
}
