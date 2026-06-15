namespace Zurvan.Dto.Portal;

public sealed class UsageSummaryDto
{
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public int TotalCalls { get; init; }
    public int SuccessCount { get; init; }
    public int FailCount { get; init; }
    public double SuccessRate { get; init; }
    public int AvgLatencyMs { get; init; }
    public QuotaDto Quota { get; init; } = new();
}

public sealed class QuotaDto
{
    public long Limit { get; init; }
    public int Used { get; init; }
    public long Remaining { get; init; }
}

public sealed class DailyUsageDto
{
    public DateOnly Date { get; init; }
    public int TotalCalls { get; init; }
    public int SuccessCount { get; init; }
    public int FailCount { get; init; }
}

public sealed class ServiceUsageDto
{
    public int? ServiceId { get; init; }
    public string ServiceName { get; init; } = "-";
    public string ServiceVersion { get; init; } = "-";
    public int TotalCalls { get; init; }
    public int FailCount { get; init; }
    public double FailRate { get; init; }
    public int AvgLatencyMs { get; init; }
}

public sealed class RecentCallDto
{
    public long Id { get; init; }
    public string ServiceName { get; init; } = "-";
    public string EndpointPath { get; init; } = "-";
    public string Method { get; init; } = "-";
    public int StatusCode { get; init; }
    public string Outcome { get; init; } = "-";
    public long ElapsedMs { get; init; }
    public string? CorrelationId { get; init; }
    public DateTime OccurredAt { get; init; }
}

public sealed class UsageDashboardDto
{
    public UsageSummaryDto Summary { get; init; } = new();
    public IReadOnlyList<DailyUsageDto> Daily { get; init; } = [];
    public IReadOnlyList<ServiceUsageDto> ByService { get; init; } = [];
    public IReadOnlyList<RecentCallDto> RecentCalls { get; init; } = [];
}
