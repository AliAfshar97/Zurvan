using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Zurvan.Cache;
using Zurvan.Config;
using Zurvan.Context;
using Zurvan.Dto.Admin;

namespace Zurvan.Service;

public class AdminMonitoringService(
    EsbDbContext db,
    ServiceCallStatsCache statsCache,
    RedisCacheService redisCache,
    IOptions<AppSettings> options)
{
    private readonly MonitoringCacheSetting _cacheSettings = options.Value.MonitoringCache ?? new MonitoringCacheSetting();

    public Task<OperationsCenterDto> GetOperationsCenterAsync(CancellationToken ct = default)
    {
        return redisCache.GetOrSetAsync(
            "stats:dto:operations-center",
            BuildOperationsCenterAsync,
            TimeSpan.FromSeconds(_cacheSettings.OperationsCenterSeconds),
            ct);
    }

    public Task<LiveStatsDto> GetLiveStatsAsync(CancellationToken ct = default)
    {
        return redisCache.GetOrSetAsync(
            "stats:dto:live",
            BuildLiveStatsAsync,
            TimeSpan.FromSeconds(_cacheSettings.LiveStatsSeconds),
            ct);
    }

    public async Task<PagedResult<AdminServiceCallDto>> GetServiceCallsAsync(
        ServiceCallFilter filter, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = ApplyServiceCallFilter(db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls(), filter);
        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => MapServiceCall(x))
            .ToListAsync(ct);

        return new PagedResult<AdminServiceCallDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public async Task<PagedResult<AdminAuditLogDto>> GetAuditLogsAsync(
        AuditLogFilter filter, int page = 1, int pageSize = 50, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 200);

        var query = ApplyAuditFilter(db.AuditLogs.AsNoTracking(), filter);
        var total = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(x => x.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new AdminAuditLogDto
            {
                Id = x.Id,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Action = x.Action,
                UserName = x.UserName,
                Source = x.Source,
                IpAddress = x.IpAddress,
                OccurredAt = x.OccurredAt
            })
            .ToListAsync(ct);

        return new PagedResult<AdminAuditLogDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total
        };
    }

    public Task<IReadOnlyList<ThreatAlertDto>> GetThreatsAsync(CancellationToken ct = default)
    {
        return redisCache.GetOrSetAsync(
            "stats:dto:threats",
            DetectThreatsAsync,
            TimeSpan.FromSeconds(_cacheSettings.ThreatsSeconds),
            ct);
    }

    public async Task<IReadOnlyList<ServiceHealthDto>> GetServiceHealthAsync(CancellationToken ct = default)
    {
        return await BuildServiceHealthAsync(ct);
    }

    public async Task<IReadOnlyList<OperationTrafficDto>> GetOperationTrafficAsync(CancellationToken ct = default)
    {
        return await BuildOperationTrafficAsync(ct);
    }

    private async Task<OperationsCenterDto> BuildOperationsCenterAsync(CancellationToken ct)
    {
        var live = await BuildLiveStatsAsync(ct);
        var services = await BuildServiceHealthAsync(ct);
        var operations = await BuildOperationTrafficAsync(ct);
        var threats = await DetectThreatsAsync(ct);

        var recentCalls = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .OrderByDescending(x => x.OccurredAt)
            .Take(25)
            .Select(x => MapServiceCall(x))
            .ToListAsync(ct);

        var recentAudit = await db.AuditLogs.AsNoTracking()
            .OrderByDescending(x => x.OccurredAt)
            .Take(15)
            .Select(x => new AdminAuditLogDto
            {
                Id = x.Id,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Action = x.Action,
                UserName = x.UserName,
                Source = x.Source,
                IpAddress = x.IpAddress,
                OccurredAt = x.OccurredAt
            })
            .ToListAsync(ct);

        var hourlyTraffic = await BuildHourlyTrafficAsync(ct);

        return new OperationsCenterDto
        {
            Live = new LiveStatsDto
            {
                CallsLast5Min = live.CallsLast5Min,
                CallsLastHour = live.CallsLastHour,
                CallsToday = live.CallsToday,
                SuccessLastHour = live.SuccessLastHour,
                FailLastHour = live.FailLastHour,
                UnauthorizedLastHour = live.UnauthorizedLastHour,
                SuccessRateLastHour = live.SuccessRateLastHour,
                AvgLatencyLastHour = live.AvgLatencyLastHour,
                ActiveServices = live.ActiveServices,
                ThreatCount = threats.Count,
                GeneratedAt = live.GeneratedAt
            },
            Services = services,
            Operations = operations,
            Threats = threats,
            RecentCalls = recentCalls,
            RecentAudit = recentAudit,
            HourlyTraffic = hourlyTraffic
        };
    }

    private async Task<LiveStatsDto> BuildLiveStatsAsync(CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        var fiveMinAgo = now.AddMinutes(-5);
        var hourAgo = now.AddHours(-1);
        var today = now.Date;

        if (statsCache.IsAvailable)
        {
            var last5 = await statsCache.GetGlobalStatsAsync(fiveMinAgo, now, ct);
            var lastHour = await statsCache.GetGlobalStatsAsync(hourAgo, now, ct);
            var todayStats = await statsCache.GetGlobalStatsAsync(today, now, ct);

            return new LiveStatsDto
            {
                CallsLast5Min = last5.Total,
                CallsLastHour = lastHour.Total,
                CallsToday = todayStats.Total,
                SuccessLastHour = lastHour.Success,
                FailLastHour = lastHour.Fail,
                UnauthorizedLastHour = lastHour.Unauthorized,
                SuccessRateLastHour = lastHour.Total == 0 ? 100 : Math.Round(lastHour.Success * 100.0 / lastHour.Total, 1),
                AvgLatencyLastHour = lastHour.AvgLatencyMs,
                ActiveServices = await db.Services.AsNoTracking().CountAsync(x => x.IsActive, ct),
                GeneratedAt = now
            };
        }

        var hourLogs = db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls().Where(x => x.OccurredAt >= hourAgo);

        var callsLastHour = await hourLogs.CountAsync(ct);
        var successLastHour = await hourLogs.CountAsync(x => x.Outcome == "Success", ct);
        var failLastHour = await hourLogs.CountAsync(x => x.Outcome == "Fail", ct);
        var unauthorized = await hourLogs.CountAsync(x => x.StatusCode == 401, ct);
        var avgLatency = callsLastHour == 0
            ? 0
            : (int)await hourLogs.AverageAsync(x => (double)x.ElapsedMs, ct);

        return new LiveStatsDto
        {
            CallsLast5Min = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .CountAsync(x => x.OccurredAt >= fiveMinAgo, ct),
            CallsLastHour = callsLastHour,
            CallsToday = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .CountAsync(x => x.OccurredAt >= today, ct),
            SuccessLastHour = successLastHour,
            FailLastHour = failLastHour,
            UnauthorizedLastHour = unauthorized,
            SuccessRateLastHour = callsLastHour == 0 ? 100 : Math.Round(successLastHour * 100.0 / callsLastHour, 1),
            AvgLatencyLastHour = avgLatency,
            ActiveServices = await db.Services.AsNoTracking().CountAsync(x => x.IsActive, ct),
            GeneratedAt = now
        };
    }

    private async Task<IReadOnlyList<ServiceHealthDto>> BuildServiceHealthAsync(CancellationToken ct)
    {
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var now = DateTime.UtcNow;

        var registeredServices = await db.Services.AsNoTracking()
            .Select(s => new { s.Id, s.Name, s.Version, s.IsActive })
            .ToListAsync(ct);

        Dictionary<int, EntityCallStats> statsByService;
        List<(string ServiceName, int Calls, int Fails, int AvgLatency, DateTime? LastCall)> orphanStats;

        if (statsCache.IsAvailable)
        {
            statsByService = await statsCache.GetServiceStatsAsync(hourAgo, now, ct);
            orphanStats = [];
        }
        else
        {
            var callStats = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .Where(x => x.OccurredAt >= hourAgo && x.ServiceId != null)
                .GroupBy(x => x.ServiceId)
                .Select(g => new
                {
                    ServiceId = g.Key!.Value,
                    Calls = g.Count(),
                    Fails = g.Count(x => x.Outcome == "Fail"),
                    AvgLatency = (int)g.Average(x => (double)x.ElapsedMs),
                    LastCall = g.Max(x => x.OccurredAt)
                })
                .ToListAsync(ct);

            statsByService = callStats.ToDictionary(
                x => x.ServiceId,
                x => new EntityCallStats
                {
                    Total = x.Calls,
                    Fail = x.Fails,
                    LatencySumMs = x.AvgLatency * x.Calls,
                    LastCallAt = x.LastCall
                });

            var orphanRows = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .Where(x => x.OccurredAt >= hourAgo && x.ServiceId == null && x.ServiceName != null)
                .GroupBy(x => x.ServiceName)
                .Select(g => new
                {
                    ServiceName = g.Key!,
                    Calls = g.Count(),
                    Fails = g.Count(x => x.Outcome == "Fail"),
                    AvgLatency = (int)g.Average(x => (double)x.ElapsedMs),
                    LastCall = g.Max(x => x.OccurredAt)
                })
                .ToListAsync(ct);

            orphanStats = orphanRows
                .Select(x => (x.ServiceName, x.Calls, x.Fails, x.AvgLatency, (DateTime?)x.LastCall))
                .ToList();
        }

        var results = registeredServices.Select(s =>
        {
            statsByService.TryGetValue(s.Id, out var stat);
            var calls = stat?.Total ?? 0;
            var fails = stat?.Fail ?? 0;
            var failRate = stat?.FailRate ?? 0;

            return new ServiceHealthDto
            {
                ServiceId = s.Id,
                ServiceName = s.Name,
                Version = s.Version,
                IsActive = s.IsActive,
                CallsLastHour = calls,
                FailLastHour = fails,
                FailRate = failRate,
                AvgLatencyMs = stat?.AvgLatencyMs ?? 0,
                LastCallAt = stat?.LastCallAt,
                Status = DetermineHealthStatus(s.IsActive, calls, failRate)
            };
        }).OrderByDescending(x => x.CallsLastHour).ToList();

        foreach (var orphan in orphanStats)
        {
            var failRate = orphan.Calls == 0 ? 0 : Math.Round(orphan.Fails * 100.0 / orphan.Calls, 1);
            results.Add(new ServiceHealthDto
            {
                ServiceName = orphan.ServiceName,
                Version = "-",
                IsActive = false,
                CallsLastHour = orphan.Calls,
                FailLastHour = orphan.Fails,
                FailRate = failRate,
                AvgLatencyMs = orphan.AvgLatency,
                LastCallAt = orphan.LastCall,
                Status = DetermineHealthStatus(false, orphan.Calls, failRate)
            });
        }

        return results;
    }

    private async Task<IReadOnlyList<OperationTrafficDto>> BuildOperationTrafficAsync(CancellationToken ct)
    {
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var now = DateTime.UtcNow;

        var registered = await (
            from op in db.Operations.AsNoTracking()
            join svc in db.Services.AsNoTracking() on op.ServiceId equals svc.Id
            orderby svc.Name, svc.Version, op.Priority, op.Path
            select new
            {
                op.Id,
                op.Path,
                op.HttpMethod,
                ServiceName = svc.Name,
                ServiceVersion = svc.Version
            }).ToListAsync(ct);

        Dictionary<int, EntityCallStats> statsByOperation;
        if (statsCache.IsAvailable)
        {
            statsByOperation = await statsCache.GetOperationStatsAsync(hourAgo, now, ct);
        }
        else
        {
            var callStats = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .Where(x => x.OccurredAt >= hourAgo && x.OperationId != null)
                .GroupBy(x => x.OperationId!.Value)
                .Select(g => new
                {
                    OperationId = g.Key,
                    Calls = g.Count(),
                    Fails = g.Count(x => x.Outcome == "Fail"),
                    AvgLatency = (int)g.Average(x => (double)x.ElapsedMs),
                    LastCall = g.Max(x => x.OccurredAt)
                })
                .ToListAsync(ct);

            statsByOperation = callStats.ToDictionary(
                x => x.OperationId,
                x => new EntityCallStats
                {
                    Total = x.Calls,
                    Fail = x.Fails,
                    LatencySumMs = x.AvgLatency * x.Calls,
                    LastCallAt = x.LastCall
                });
        }

        var results = registered.Select(op =>
        {
            statsByOperation.TryGetValue(op.Id, out var stat);
            var calls = stat?.Total ?? 0;
            var fails = stat?.Fail ?? 0;
            var failRate = stat?.FailRate ?? 0;

            return new OperationTrafficDto
            {
                OperationId = op.Id,
                ServiceName = op.ServiceName,
                ServiceVersion = op.ServiceVersion,
                HttpMethod = op.HttpMethod,
                Path = op.Path,
                CallsLastHour = calls,
                FailLastHour = fails,
                FailRate = failRate,
                AvgLatencyMs = stat?.AvgLatencyMs ?? 0,
                LastCallAt = stat?.LastCallAt,
                Status = DetermineHealthStatus(true, calls, failRate)
            };
        }).ToList();

        return results
            .OrderByDescending(x => x.CallsLastHour)
            .ThenBy(x => x.ServiceName)
            .ThenBy(x => x.Path)
            .ToList();
    }

    private async Task<IReadOnlyList<ThreatAlertDto>> DetectThreatsAsync(CancellationToken ct)
    {
        var threats = new List<ThreatAlertDto>();
        var hourAgo = DateTime.UtcNow.AddHours(-1);
        var now = DateTime.UtcNow;

        var unauthorized = statsCache.IsAvailable
            ? (await statsCache.GetGlobalStatsAsync(hourAgo, now, ct)).Unauthorized
            : await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .CountAsync(x => x.OccurredAt >= hourAgo && x.StatusCode == 401, ct);
        if (unauthorized >= 10)
        {
            threats.Add(new ThreatAlertDto
            {
                Severity = unauthorized >= 50 ? "Critical" : "High",
                Type = "UnauthorizedAccess",
                Title = "Unauthorized access spike",
                Description = $"{unauthorized} failed authentication attempts in the last hour.",
                Count = unauthorized,
                DetectedAt = now
            });
        }

        List<(int? ServiceId, string? ServiceName, int Calls, int Fails)> serviceFails;
        if (statsCache.IsAvailable)
        {
            var serviceStats = await statsCache.GetServiceStatsAsync(hourAgo, now, ct);
            var serviceNames = await db.Services.AsNoTracking()
                .Where(s => serviceStats.Keys.Contains(s.Id))
                .Select(s => new { s.Id, s.Name })
                .ToDictionaryAsync(x => x.Id, x => x.Name, ct);

            serviceFails = serviceStats
                .Where(x => x.Value.Total >= 10 && x.Value.FailRate >= 20)
                .Select(x => ((int?)x.Key, serviceNames.GetValueOrDefault(x.Key), x.Value.Total, x.Value.Fail))
                .ToList();
        }
        else
        {
            var rows = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
                .Where(x => x.OccurredAt >= hourAgo && x.ServiceId != null)
                .GroupBy(x => new { x.ServiceId, x.ServiceName })
                .Select(g => new
                {
                    g.Key.ServiceId,
                    g.Key.ServiceName,
                    Calls = g.Count(),
                    Fails = g.Count(x => x.Outcome == "Fail")
                })
                .Where(x => x.Calls >= 10 && x.Fails * 100.0 / x.Calls >= 20)
                .ToListAsync(ct);

            serviceFails = rows
                .Select(x => (x.ServiceId, x.ServiceName, x.Calls, x.Fails))
                .ToList();
        }

        foreach (var svc in serviceFails)
        {
            threats.Add(new ThreatAlertDto
            {
                Severity = svc.Fails * 100.0 / svc.Calls >= 50 ? "Critical" : "High",
                Type = "ServiceFailure",
                Title = $"Service degradation: {svc.ServiceName}",
                Description = $"{svc.Fails} of {svc.Calls} calls failed in the last hour ({Math.Round(svc.Fails * 100.0 / svc.Calls, 1)}%).",
                ServiceName = svc.ServiceName,
                Count = svc.Fails,
                DetectedAt = now
            });
        }

        var userAbuse = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .Where(x => x.OccurredAt >= hourAgo && x.UserId > 0)
            .GroupBy(x => new { x.UserId, x.UserName })
            .Select(g => new
            {
                g.Key.UserId,
                g.Key.UserName,
                Fails = g.Count(x => x.Outcome == "Fail")
            })
            .Where(x => x.Fails >= 20)
            .ToListAsync(ct);

        foreach (var user in userAbuse)
        {
            threats.Add(new ThreatAlertDto
            {
                Severity = "Warning",
                Type = "UserAbuse",
                Title = $"High failure rate: {user.UserName ?? $"User #{user.UserId}"}",
                Description = $"{user.Fails} failed calls from this user in the last hour.",
                UserName = user.UserName,
                Count = user.Fails,
                DetectedAt = now
            });
        }

        var inactiveTraffic = await (
            from log in db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            join svc in db.Services.AsNoTracking() on log.ServiceId equals svc.Id
            where log.OccurredAt >= hourAgo && !svc.IsActive
            group log by new { svc.Id, svc.Name } into g
            select new { g.Key.Name, Calls = g.Count() }
        ).Where(x => x.Calls >= 5).ToListAsync(ct);

        foreach (var item in inactiveTraffic)
        {
            threats.Add(new ThreatAlertDto
            {
                Severity = "Warning",
                Type = "InactiveService",
                Title = $"Traffic to inactive service: {item.Name}",
                Description = $"{item.Calls} calls routed to a disabled service in the last hour.",
                ServiceName = item.Name,
                Count = item.Calls,
                DetectedAt = now
            });
        }

        var serverErrors = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .CountAsync(x => x.OccurredAt >= hourAgo && x.StatusCode >= 500, ct);
        if (serverErrors >= 5)
        {
            threats.Add(new ThreatAlertDto
            {
                Severity = "Critical",
                Type = "ServerError",
                Title = "Backend server errors",
                Description = $"{serverErrors} HTTP 5xx responses in the last hour.",
                Count = serverErrors,
                DetectedAt = now
            });
        }

        return threats
            .OrderByDescending(x => x.Severity == "Critical")
            .ThenByDescending(x => x.Severity == "High")
            .ThenByDescending(x => x.Count)
            .ToList();
    }

    private async Task<IReadOnlyList<HourlyTrafficDto>> BuildHourlyTrafficAsync(CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddHours(-24);
        var now = DateTime.UtcNow;

        if (statsCache.IsAvailable)
        {
            var hourly = await statsCache.GetHourlyTrafficAsync(since, now, ct);
            if (hourly.Count > 0)
            {
                return hourly
                    .Select(x => new HourlyTrafficDto
                    {
                        Hour = x.Hour,
                        Total = x.Total,
                        Success = x.Success,
                        Fail = x.Fail
                    })
                    .ToList();
            }
        }

        var logs = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .Where(x => x.OccurredAt >= since)
            .Select(x => new { x.OccurredAt, x.Outcome })
            .ToListAsync(ct);

        return Enumerable.Range(0, 24)
            .Select(offset =>
            {
                var hourStart = DateTime.UtcNow.Date.AddHours(DateTime.UtcNow.Hour).AddHours(-23 + offset);
                var hourEnd = hourStart.AddHours(1);
                var inHour = logs.Where(x => x.OccurredAt >= hourStart && x.OccurredAt < hourEnd).ToList();
                return new HourlyTrafficDto
                {
                    Hour = hourStart.Hour,
                    Total = inHour.Count,
                    Success = inHour.Count(x => x.Outcome == "Success"),
                    Fail = inHour.Count(x => x.Outcome == "Fail")
                };
            })
            .ToList();
    }

    private static string DetermineHealthStatus(bool isActive, int calls, double failRate)
    {
        if (!isActive && calls > 0) return "Inactive";
        if (calls == 0) return isActive ? "Idle" : "Disabled";
        if (failRate >= 50) return "Down";
        if (failRate >= 15) return "Degraded";
        return "Healthy";
    }

    private static IQueryable<Entities.ServiceCallLog> ApplyServiceCallFilter(
        IQueryable<Entities.ServiceCallLog> query, ServiceCallFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.Outcome))
            query = query.Where(x => x.Outcome == filter.Outcome);

        if (filter.ServiceId.HasValue)
            query = query.Where(x => x.ServiceId == filter.ServiceId);

        if (filter.UserId.HasValue)
            query = query.Where(x => x.UserId == filter.UserId);

        if (filter.StatusCode.HasValue)
            query = query.Where(x => x.StatusCode == filter.StatusCode);

        if (filter.From.HasValue)
            query = query.Where(x => x.OccurredAt >= filter.From.Value);

        if (filter.To.HasValue)
            query = query.Where(x => x.OccurredAt < filter.To.Value.AddDays(1));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(x =>
                (x.UserName != null && x.UserName.Contains(term)) ||
                (x.ServiceName != null && x.ServiceName.Contains(term)) ||
                (x.Path.Contains(term)) ||
                (x.CorrelationId != null && x.CorrelationId.Contains(term)) ||
                (x.IpAddress != null && x.IpAddress.Contains(term)));
        }

        return query;
    }

    private static IQueryable<Entities.AuditLog> ApplyAuditFilter(
        IQueryable<Entities.AuditLog> query, AuditLogFilter filter)
    {
        if (!string.IsNullOrWhiteSpace(filter.EntityType))
            query = query.Where(x => x.EntityType == filter.EntityType);

        if (!string.IsNullOrWhiteSpace(filter.Action))
            query = query.Where(x => x.Action == filter.Action);

        if (!string.IsNullOrWhiteSpace(filter.Source))
            query = query.Where(x => x.Source == filter.Source);

        if (filter.From.HasValue)
            query = query.Where(x => x.OccurredAt >= filter.From.Value);

        if (filter.To.HasValue)
            query = query.Where(x => x.OccurredAt < filter.To.Value.AddDays(1));

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(x =>
                x.EntityType.Contains(term) ||
                x.EntityId.Contains(term) ||
                (x.UserName != null && x.UserName.Contains(term)) ||
                (x.Changes != null && x.Changes.Contains(term)));
        }

        return query;
    }

    private static AdminServiceCallDto MapServiceCall(Entities.ServiceCallLog x) => new()
    {
        Id = x.Id,
        UserId = x.UserId,
        UserName = x.UserId == 0 ? "anonymous" : (x.UserName ?? $"User #{x.UserId}"),
        ServiceName = x.ServiceName ?? "-",
        EndpointPath = x.EndpointPath ?? "-",
        Method = x.Method,
        Path = x.Path,
        StatusCode = x.StatusCode,
        Outcome = x.Outcome,
        ElapsedMs = x.ElapsedMs,
        IpAddress = x.IpAddress,
        CorrelationId = x.CorrelationId,
        OccurredAt = x.OccurredAt
    };
}
