namespace Zurvan.Dto.Admin;

public sealed class OperationsCenterDto
{
    public LiveStatsDto Live { get; init; } = new();
    public IReadOnlyList<ServiceHealthDto> Services { get; init; } = [];
    public IReadOnlyList<OperationTrafficDto> Operations { get; init; } = [];
    public IReadOnlyList<ThreatAlertDto> Threats { get; init; } = [];
    public IReadOnlyList<AdminServiceCallDto> RecentCalls { get; init; } = [];
    public IReadOnlyList<AdminAuditLogDto> RecentAudit { get; init; } = [];
    public IReadOnlyList<HourlyTrafficDto> HourlyTraffic { get; init; } = [];
}

public sealed class LiveStatsDto
{
    public int CallsLast5Min { get; init; }
    public int CallsLastHour { get; init; }
    public int CallsToday { get; init; }
    public int SuccessLastHour { get; init; }
    public int FailLastHour { get; init; }
    public int UnauthorizedLastHour { get; init; }
    public double SuccessRateLastHour { get; init; }
    public int AvgLatencyLastHour { get; init; }
    public int ActiveServices { get; init; }
    public int ThreatCount { get; init; }
    public DateTime GeneratedAt { get; init; }
}

public sealed class ServiceHealthDto
{
    public int? ServiceId { get; init; }
    public string ServiceName { get; init; } = "-";
    public string Version { get; init; } = "-";
    public bool IsActive { get; init; }
    public string Status { get; init; } = "Unknown";
    public int CallsLastHour { get; init; }
    public int FailLastHour { get; init; }
    public double FailRate { get; init; }
    public int AvgLatencyMs { get; init; }
    public DateTime? LastCallAt { get; init; }
}

public sealed class OperationTrafficDto
{
    public int OperationId { get; init; }
    public string ServiceName { get; init; } = "-";
    public string ServiceVersion { get; init; } = "-";
    public string HttpMethod { get; init; } = "-";
    public string Path { get; init; } = "-";
    public int CallsLastHour { get; init; }
    public int FailLastHour { get; init; }
    public double FailRate { get; init; }
    public int AvgLatencyMs { get; init; }
    public DateTime? LastCallAt { get; init; }
    public string Status { get; init; } = "Idle";
}

public sealed class ThreatAlertDto
{
    public string Severity { get; init; } = "Warning";
    public string Type { get; init; } = null!;
    public string Title { get; init; } = null!;
    public string Description { get; init; } = null!;
    public string? ServiceName { get; init; }
    public string? UserName { get; init; }
    public int Count { get; init; }
    public DateTime DetectedAt { get; init; }
}

public sealed class AdminServiceCallDto
{
    public long Id { get; init; }
    public int UserId { get; init; }
    public string UserName { get; init; } = "-";
    public string ServiceName { get; init; } = "-";
    public string EndpointPath { get; init; } = "-";
    public string Method { get; init; } = "-";
    public string Path { get; init; } = "-";
    public int StatusCode { get; init; }
    public string Outcome { get; init; } = "-";
    public long ElapsedMs { get; init; }
    public string? IpAddress { get; init; }
    public string? CorrelationId { get; init; }
    public DateTime OccurredAt { get; init; }
}

public sealed class AdminAuditLogDto
{
    public long Id { get; init; }
    public string EntityType { get; init; } = "-";
    public string EntityId { get; init; } = "-";
    public string Action { get; init; } = "-";
    public string? UserName { get; init; }
    public string? Source { get; init; }
    public string? IpAddress { get; init; }
    public DateTime OccurredAt { get; init; }
}

public sealed class HourlyTrafficDto
{
    public int Hour { get; init; }
    public int Total { get; init; }
    public int Success { get; init; }
    public int Fail { get; init; }
}

public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalCount { get; init; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed class ServiceCallFilter
{
    public string? Outcome { get; init; }
    public int? ServiceId { get; init; }
    public int? UserId { get; init; }
    public int? StatusCode { get; init; }
    public string? Search { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}

public sealed class AuditLogFilter
{
    public string? EntityType { get; init; }
    public string? Action { get; init; }
    public string? Source { get; init; }
    public string? Search { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
}
