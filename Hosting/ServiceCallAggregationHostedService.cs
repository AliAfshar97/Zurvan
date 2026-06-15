using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Service;

namespace Zurvan.Hosting;

public class ServiceCallAggregationHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<ServiceCallAggregationHostedService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await AggregateAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Service call aggregation failed");
            }

            await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
        }
    }

    private async Task AggregateAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EsbDbContext>();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var fromDate = today.AddDays(-2);

        var rawGroups = await db.ServiceCallLogs.AsNoTracking().WhereGatewayApiCalls()
            .Where(x => x.OccurredAt >= fromDate.ToDateTime(TimeOnly.MinValue))
            .GroupBy(x => new
            {
                x.UserId,
                x.ServiceId,
                Date = DateOnly.FromDateTime(x.OccurredAt)
            })
            .Select(g => new
            {
                g.Key.UserId,
                g.Key.ServiceId,
                g.Key.Date,
                TotalCalls = g.Count(),
                SuccessCount = g.Count(x => x.Outcome == "Success"),
                FailCount = g.Count(x => x.Outcome == "Fail"),
                AvgElapsedMs = (int)g.Average(x => (double)x.ElapsedMs),
                MaxElapsedMs = g.Max(x => x.ElapsedMs)
            })
            .ToListAsync(ct);

        foreach (var group in rawGroups)
        {
            var existing = await db.ServiceCallDailySummaries
                .FirstOrDefaultAsync(x =>
                    x.UserId == group.UserId &&
                    x.ServiceId == group.ServiceId &&
                    x.Date == group.Date, ct);

            if (existing is null)
            {
                db.ServiceCallDailySummaries.Add(new Entities.ServiceCallDailySummary
                {
                    UserId = group.UserId,
                    ServiceId = group.ServiceId,
                    Date = group.Date,
                    TotalCalls = group.TotalCalls,
                    SuccessCount = group.SuccessCount,
                    FailCount = group.FailCount,
                    AvgElapsedMs = group.AvgElapsedMs,
                    MaxElapsedMs = group.MaxElapsedMs
                });
            }
            else
            {
                existing.TotalCalls = group.TotalCalls;
                existing.SuccessCount = group.SuccessCount;
                existing.FailCount = group.FailCount;
                existing.AvgElapsedMs = group.AvgElapsedMs;
                existing.MaxElapsedMs = group.MaxElapsedMs;
            }
        }

        if (rawGroups.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
