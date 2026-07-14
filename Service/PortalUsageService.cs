using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Zurvan.Cache;
using Zurvan.Config;
using Zurvan.Context;
using Zurvan.Dto.Portal;

namespace Zurvan.Service;

public class PortalUsageService(
    EsbDbContext db,
    ServiceCallStatsCache statsCache,
    RedisCacheService redisCache,
    IOptions<AppSettings> options)
{
    private readonly MonitoringCacheSetting _cacheSettings = options.Value.MonitoringCache ?? new MonitoringCacheSetting();

    public Task<UsageDashboardDto> GetDashboardAsync(int userId, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var (rangeFrom, rangeTo) = NormalizeRange(from, to);
        var cacheKey = $"stats:portal:dashboard:{userId}:{rangeFrom:yyyyMMdd}:{rangeTo:yyyyMMdd}";

        return redisCache.GetOrSetAsync(cacheKey, async token =>
        {
            var summary = await GetSummaryAsync(userId, rangeFrom, rangeTo, token);
            var daily = await GetDailyAsync(userId, rangeFrom, rangeTo, token);
            var byService = await GetByServiceAsync(userId, rangeFrom, rangeTo, token);
            var recent = await GetRecentCallsAsync(userId, 1, 20, token);

            return new UsageDashboardDto
            {
                Summary = summary,
                Daily = daily,
                ByService = byService,
                RecentCalls = recent
            };
        }, TimeSpan.FromSeconds(_cacheSettings.PortalUsageSeconds), ct);
    }

    public async Task<UsageSummaryDto> GetSummaryAsync(int userId, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var (rangeFrom, rangeTo) = NormalizeRange(from, to);
        var subscribedServiceIds = await GetSubscribedServiceIdsAsync(userId, ct);

        int total;
        int success;
        int fail;
        int avgLatency;

        if (CanUseStatsCache(rangeFrom, rangeTo) && statsCache.IsAvailable)
        {
            var stats = await statsCache.GetUserStatsAsync(userId, rangeFrom, rangeTo, ct);
            total = stats.Total;
            success = stats.Success;
            fail = stats.Fail;
            avgLatency = stats.AvgLatencyMs;
        }
        else
        {
            var logs = db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .Where(x => x.UserId == userId)
                .Where(x => x.OccurredAt >= rangeFrom && x.OccurredAt < rangeTo);

            if (subscribedServiceIds.Count > 0)
                logs = logs.Where(x => x.ServiceId == null || subscribedServiceIds.Contains(x.ServiceId.Value));

            total = await logs.CountAsync(ct);
            success = await logs.CountAsync(x => x.Outcome == "Success", ct);
            fail = total - success;
            avgLatency = total == 0
                ? 0
                : (int)await logs.AverageAsync(x => (double)x.ElapsedMs, ct);
        }

        var quota = await GetQuotaAsync(userId, rangeFrom, rangeTo, ct);

        return new UsageSummaryDto
        {
            From = rangeFrom,
            To = rangeTo,
            TotalCalls = total,
            SuccessCount = success,
            FailCount = fail,
            SuccessRate = total == 0 ? 0 : Math.Round(success * 100.0 / total, 1),
            AvgLatencyMs = avgLatency,
            Quota = quota
        };
    }

    public async Task<IReadOnlyList<DailyUsageDto>> GetDailyAsync(int userId, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var (rangeFrom, rangeTo) = NormalizeRange(from, to);
        var fromDate = DateOnly.FromDateTime(rangeFrom);
        var toDate = DateOnly.FromDateTime(rangeTo.AddDays(-1));

        var summaries = await db.ServiceCallDailySummaries.AsNoTracking()
            .Where(x => x.UserId == userId)
            .Where(x => x.Date >= fromDate && x.Date <= toDate)
            .GroupBy(x => x.Date)
            .Select(g => new DailyUsageDto
            {
                Date = g.Key,
                TotalCalls = g.Sum(x => x.TotalCalls),
                SuccessCount = g.Sum(x => x.SuccessCount),
                FailCount = g.Sum(x => x.FailCount)
            })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);

        if (summaries.Count > 0)
            return summaries;

        if (CanUseStatsCache(rangeFrom, rangeTo) && statsCache.IsAvailable)
        {
            var days = new List<DailyUsageDto>();
            for (var day = fromDate; day <= toDate; day = day.AddDays(1))
            {
                var dayStart = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
                var dayEnd = dayStart.AddDays(1);
                var stats = await statsCache.GetUserStatsAsync(userId, dayStart, dayEnd, ct);
                days.Add(new DailyUsageDto
                {
                    Date = day,
                    TotalCalls = stats.Total,
                    SuccessCount = stats.Success,
                    FailCount = stats.Fail
                });
            }

            if (days.Any(x => x.TotalCalls > 0))
                return days;
        }

        return await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .Where(x => x.UserId == userId)
            .Where(x => x.OccurredAt >= rangeFrom && x.OccurredAt < rangeTo)
            .GroupBy(x => DateOnly.FromDateTime(x.OccurredAt))
            .Select(g => new DailyUsageDto
            {
                Date = g.Key,
                TotalCalls = g.Count(),
                SuccessCount = g.Count(x => x.Outcome == "Success"),
                FailCount = g.Count(x => x.Outcome == "Fail")
            })
            .OrderBy(x => x.Date)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ServiceUsageDto>> GetByServiceAsync(int userId, DateTime? from = null, DateTime? to = null, CancellationToken ct = default)
    {
        var (rangeFrom, rangeTo) = NormalizeRange(from, to);

        if (CanUseStatsCache(rangeFrom, rangeTo) && statsCache.IsAvailable)
        {
            var stats = await statsCache.GetUserServiceStatsAsync(userId, rangeFrom, rangeTo, ct);
            if (stats.Count > 0)
            {
                var serviceNames = await db.Services.AsNoTracking()
                    .Where(s => stats.Keys.Contains(s.Id))
                    .Select(s => new { s.Id, s.Name, s.Version })
                    .ToListAsync(ct);

                return stats
                    .Select(x =>
                    {
                        var service = serviceNames.FirstOrDefault(s => s.Id == x.Key);
                        var total = x.Value.Total;
                        var fail = x.Value.Fail;
                        return new ServiceUsageDto
                        {
                            ServiceId = x.Key,
                            ServiceName = service?.Name ?? "-",
                            ServiceVersion = service?.Version ?? "-",
                            TotalCalls = total,
                            FailCount = fail,
                            FailRate = total == 0 ? 0 : Math.Round(fail * 100.0 / total, 1),
                            AvgLatencyMs = x.Value.AvgLatencyMs
                        };
                    })
                    .OrderByDescending(x => x.TotalCalls)
                    .ToList();
            }
        }

        var rows = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .Where(x => x.UserId == userId)
            .Where(x => x.OccurredAt >= rangeFrom && x.OccurredAt < rangeTo)
            .GroupBy(x => new { x.ServiceId, x.ServiceName, x.ServiceVersion })
            .Select(g => new
            {
                g.Key.ServiceId,
                g.Key.ServiceName,
                g.Key.ServiceVersion,
                TotalCalls = g.Count(),
                FailCount = g.Count(x => x.Outcome == "Fail"),
                AvgLatencyMs = (int)g.Average(x => (double)x.ElapsedMs)
            })
            .OrderByDescending(x => x.TotalCalls)
            .ToListAsync(ct);

        return rows.Select(x => new ServiceUsageDto
        {
            ServiceId = x.ServiceId,
            ServiceName = x.ServiceName ?? "-",
            ServiceVersion = x.ServiceVersion ?? "-",
            TotalCalls = x.TotalCalls,
            FailCount = x.FailCount,
            FailRate = x.TotalCalls == 0 ? 0 : Math.Round(x.FailCount * 100.0 / x.TotalCalls, 1),
            AvgLatencyMs = x.AvgLatencyMs
        }).ToList();
    }

    public async Task<IReadOnlyList<RecentCallDto>> GetRecentCallsAsync(int userId, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        return await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new RecentCallDto
            {
                Id = x.Id,
                ServiceName = x.ServiceName ?? "-",
                EndpointPath = x.EndpointPath ?? "-",
                Method = x.Method,
                StatusCode = x.StatusCode,
                Outcome = x.Outcome,
                ElapsedMs = x.ElapsedMs,
                CorrelationId = x.CorrelationId,
                OccurredAt = x.OccurredAt
            })
            .ToListAsync(ct);
    }

    private async Task<QuotaDto> GetQuotaAsync(int userId, DateTime rangeFrom, DateTime rangeTo, CancellationToken ct)
    {
        var limit = await db.UserSubscriptions.AsNoTracking()
            .Where(x => x.UserId == userId && x.Active && x.Confirmed)
            .Include(x => x.SubscriptionSchema)
            .SumAsync(x => (long)x.SubscriptionSchema.Count, ct);

        int used;
        if (CanUseStatsCache(rangeFrom, rangeTo) && statsCache.IsAvailable)
        {
            used = (await statsCache.GetUserStatsAsync(userId, rangeFrom, rangeTo, ct)).Total;
        }
        else
        {
            used = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .Where(x => x.UserId == userId)
                .Where(x => x.OccurredAt >= rangeFrom && x.OccurredAt < rangeTo)
                .CountAsync(ct);
        }

        return new QuotaDto
        {
            Limit = limit,
            Used = used,
            Remaining = Math.Max(0, limit - used)
        };
    }

    private async Task<List<int>> GetSubscribedServiceIdsAsync(int userId, CancellationToken ct)
    {
        return await db.UserSubscriptions.AsNoTracking()
            .Where(x => x.UserId == userId && x.Active && x.Confirmed)
            .Select(x => x.ServiceId)
            .ToListAsync(ct);
    }

    private static bool CanUseStatsCache(DateTime rangeFrom, DateTime rangeTo) =>
        rangeTo > rangeFrom && (rangeTo - rangeFrom).TotalHours <= 26;

    private static (DateTime From, DateTime To) NormalizeRange(DateTime? from, DateTime? to)
    {
        var rangeTo = (to ?? DateTime.UtcNow).Date.AddDays(1);
        var rangeFrom = (from ?? rangeTo.AddDays(-31)).Date;
        return (rangeFrom, rangeTo);
    }
}
