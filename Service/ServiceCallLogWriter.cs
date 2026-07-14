using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Service;

public class ServiceCallLogWriter(
    IServiceScopeFactory scopeFactory,
    ServiceCallStatsCache statsCache,
    ILogger<ServiceCallLogWriter> logger)
{
    public void TryWrite(ServiceCallLog entry)
    {
        statsCache.RecordCall(entry);
        _ = WriteAsync(entry);
    }

    private async Task WriteAsync(ServiceCallLog entry)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<EsbDbContext>();
            db.ServiceCallLogs.Add(entry);
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to persist service call log for user {UserId}", entry.UserId);
        }
    }
}
