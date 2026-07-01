using Microsoft.Extensions.Options;
using StackExchange.Redis;
using Zurvan.Config;
using Zurvan.Entities;

namespace Zurvan.Service;

/// <summary>
/// Real-time service call counters in Redis (per-minute hash buckets).
/// Updated on each gateway call; read by admin monitoring and portal usage.
/// </summary>
public class ServiceCallStatsCache(
    IConnectionMultiplexer multiplexer,
    IOptions<AppSettings> options,
    ILogger<ServiceCallStatsCache> logger)
{
    private static readonly TimeSpan BucketTtl = TimeSpan.FromHours(26);

    private readonly string _prefix = options.Value.Redis.InstanceName;

    public bool IsAvailable => multiplexer.IsConnected;

    public void RecordCall(ServiceCallLog entry)
    {
        if (!ServiceCallQuery.ShouldPersistToDatabase(entry.Path))
            return;

        _ = RecordCallAsync(entry);
    }

    public async Task<GlobalCallStats> GetGlobalStatsAsync(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var stats = new GlobalCallStats();
        await foreach (var bucket in ReadGlobalBucketsAsync(from, to, ct))
            stats.Add(bucket);

        return stats;
    }

    public async Task<Dictionary<int, EntityCallStats>> GetServiceStatsAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var result = new Dictionary<int, EntityCallStats>();
        await foreach (var (minute, entries) in ReadServiceBucketsAsync(from, to, ct))
        {
            var minuteAt = ParseMinuteBucket(minute);
            foreach (var (serviceId, stats) in entries)
            {
                if (!result.TryGetValue(serviceId, out var aggregate))
                {
                    aggregate = new EntityCallStats();
                    result[serviceId] = aggregate;
                }

                aggregate.Total += stats.Total;
                aggregate.Fail += stats.Fail;
                aggregate.LatencySumMs += stats.LatencySumMs;
                if (stats.Total > 0 && (aggregate.LastCallAt is null || minuteAt > aggregate.LastCallAt))
                    aggregate.LastCallAt = minuteAt;
            }
        }

        return result;
    }

    public async Task<Dictionary<int, EntityCallStats>> GetOperationStatsAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var result = new Dictionary<int, EntityCallStats>();
        await foreach (var (minute, entries) in ReadOperationBucketsAsync(from, to, ct))
        {
            var minuteAt = ParseMinuteBucket(minute);
            foreach (var (operationId, stats) in entries)
            {
                if (!result.TryGetValue(operationId, out var aggregate))
                {
                    aggregate = new EntityCallStats();
                    result[operationId] = aggregate;
                }

                aggregate.Total += stats.Total;
                aggregate.Fail += stats.Fail;
                aggregate.LatencySumMs += stats.LatencySumMs;
                if (stats.Total > 0 && (aggregate.LastCallAt is null || minuteAt > aggregate.LastCallAt))
                    aggregate.LastCallAt = minuteAt;
            }
        }

        return result;
    }

    public async Task<GlobalCallStats> GetUserStatsAsync(int userId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var stats = new GlobalCallStats();
        await foreach (var bucket in ReadUserBucketsAsync(userId, from, to, ct))
            stats.Add(bucket);

        return stats;
    }

    public async Task<Dictionary<int, UserServiceCallStats>> GetUserServiceStatsAsync(
        int userId, DateTime from, DateTime to, CancellationToken ct = default)
    {
        var result = new Dictionary<int, UserServiceCallStats>();
        var db = GetDatabase();
        if (db is null)
            return result;

        foreach (var minute in EachMinuteBucket(from, to))
        {
            ct.ThrowIfCancellationRequested();
            var entries = await db.HashGetAllAsync(UserServiceBucketKey(minute, userId));
            foreach (var (serviceId, stats) in ParseEntityHash(entries))
            {
                if (!result.TryGetValue(serviceId, out var aggregate))
                {
                    aggregate = new UserServiceCallStats();
                    result[serviceId] = aggregate;
                }

                aggregate.Total += stats.Total;
                aggregate.Fail += stats.Fail;
                aggregate.LatencySumMs += stats.LatencySumMs;
            }
        }

        return result;
    }

    public async Task<IReadOnlyList<(int Hour, int Total, int Success, int Fail)>> GetHourlyTrafficAsync(
        DateTime from, DateTime to, CancellationToken ct = default)
    {
        var byHour = new Dictionary<int, GlobalCallStats>();
        await foreach (var (minute, stats) in ReadGlobalBucketsWithMinuteAsync(from, to, ct))
        {
            var hour = ParseMinuteBucket(minute).Hour;
            if (!byHour.TryGetValue(hour, out var aggregate))
            {
                aggregate = new GlobalCallStats();
                byHour[hour] = aggregate;
            }

            aggregate.Add(stats);
        }

        return byHour
            .OrderBy(x => x.Key)
            .Select(x => (x.Key, x.Value.Total, x.Value.Success, x.Value.Fail))
            .ToList();
    }

    private async Task RecordCallAsync(ServiceCallLog entry)
    {
        var db = GetDatabase();
        if (db is null)
            return;

        try
        {
            var minute = FormatMinuteBucket(entry.OccurredAt);
            var batch = db.CreateBatch();
            var expireTasks = new List<Task>();

            void TouchExpiry(RedisKey key) =>
                expireTasks.Add(batch.KeyExpireAsync(key, BucketTtl));

            var globalKey = GlobalBucketKey(minute);
            batch.HashIncrementAsync(globalKey, "t");
            batch.HashIncrementAsync(globalKey, entry.Outcome == "Success" ? "ok" : "fail");
            if (entry.StatusCode == 401)
                batch.HashIncrementAsync(globalKey, "401");
            batch.HashIncrementAsync(globalKey, "ms", entry.ElapsedMs);
            TouchExpiry(globalKey);

            if (entry.ServiceId is int serviceId)
            {
                var serviceKey = ServiceBucketKey(minute);
                var field = $"{serviceId}:t";
                batch.HashIncrementAsync(serviceKey, field);
                if (entry.Outcome != "Success")
                    batch.HashIncrementAsync(serviceKey, $"{serviceId}:f");
                batch.HashIncrementAsync(serviceKey, $"{serviceId}:ms", entry.ElapsedMs);
                TouchExpiry(serviceKey);
            }

            if (entry.OperationId is int operationId)
            {
                var operationKey = OperationBucketKey(minute);
                batch.HashIncrementAsync(operationKey, $"{operationId}:t");
                if (entry.Outcome != "Success")
                    batch.HashIncrementAsync(operationKey, $"{operationId}:f");
                batch.HashIncrementAsync(operationKey, $"{operationId}:ms", entry.ElapsedMs);
                TouchExpiry(operationKey);
            }

            if (entry.UserId > 0)
            {
                var userKey = UserBucketKey(minute, entry.UserId);
                batch.HashIncrementAsync(userKey, "t");
                batch.HashIncrementAsync(userKey, entry.Outcome == "Success" ? "ok" : "fail");
                batch.HashIncrementAsync(userKey, "ms", entry.ElapsedMs);
                TouchExpiry(userKey);

                if (entry.ServiceId is int userServiceId)
                {
                    var userServiceKey = UserServiceBucketKey(minute, entry.UserId);
                    batch.HashIncrementAsync(userServiceKey, $"{userServiceId}:t");
                    if (entry.Outcome != "Success")
                        batch.HashIncrementAsync(userServiceKey, $"{userServiceId}:f");
                    batch.HashIncrementAsync(userServiceKey, $"{userServiceId}:ms", entry.ElapsedMs);
                    TouchExpiry(userServiceKey);
                }
            }

            batch.Execute();
            await Task.WhenAll(expireTasks);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to record service call stats in Redis for path {Path}", entry.Path);
        }
    }

    private async IAsyncEnumerable<GlobalCallStats> ReadGlobalBucketsAsync(
        DateTime from, DateTime to, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var db = GetDatabase();
        if (db is null)
            yield break;

        foreach (var minute in EachMinuteBucket(from, to))
        {
            ct.ThrowIfCancellationRequested();
            var entries = await db.HashGetAllAsync(GlobalBucketKey(minute));
            yield return ParseGlobalHash(entries);
        }
    }

    private async IAsyncEnumerable<(string Minute, GlobalCallStats Stats)> ReadGlobalBucketsWithMinuteAsync(
        DateTime from, DateTime to, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var db = GetDatabase();
        if (db is null)
            yield break;

        foreach (var minute in EachMinuteBucket(from, to))
        {
            ct.ThrowIfCancellationRequested();
            var entries = await db.HashGetAllAsync(GlobalBucketKey(minute));
            yield return (minute, ParseGlobalHash(entries));
        }
    }

    private async IAsyncEnumerable<(string Minute, Dictionary<int, EntityCallStats> Entries)> ReadServiceBucketsAsync(
        DateTime from, DateTime to, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var db = GetDatabase();
        if (db is null)
            yield break;

        foreach (var minute in EachMinuteBucket(from, to))
        {
            ct.ThrowIfCancellationRequested();
            var entries = await db.HashGetAllAsync(ServiceBucketKey(minute));
            yield return (minute, ParseEntityHash(entries));
        }
    }

    private async IAsyncEnumerable<(string Minute, Dictionary<int, EntityCallStats> Entries)> ReadOperationBucketsAsync(
        DateTime from, DateTime to, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var db = GetDatabase();
        if (db is null)
            yield break;

        foreach (var minute in EachMinuteBucket(from, to))
        {
            ct.ThrowIfCancellationRequested();
            var entries = await db.HashGetAllAsync(OperationBucketKey(minute));
            yield return (minute, ParseEntityHash(entries));
        }
    }

    private async IAsyncEnumerable<GlobalCallStats> ReadUserBucketsAsync(
        int userId, DateTime from, DateTime to, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var db = GetDatabase();
        if (db is null)
            yield break;

        foreach (var minute in EachMinuteBucket(from, to))
        {
            ct.ThrowIfCancellationRequested();
            var entries = await db.HashGetAllAsync(UserBucketKey(minute, userId));
            yield return ParseGlobalHash(entries);
        }
    }

    private IDatabase? GetDatabase()
    {
        if (!multiplexer.IsConnected)
            return null;

        return multiplexer.GetDatabase();
    }

    private string GlobalBucketKey(string minute) => $"{_prefix}stats:{minute}:g";
    private string ServiceBucketKey(string minute) => $"{_prefix}stats:{minute}:s";
    private string OperationBucketKey(string minute) => $"{_prefix}stats:{minute}:o";
    private string UserBucketKey(string minute, int userId) => $"{_prefix}stats:{minute}:u:{userId}";
    private string UserServiceBucketKey(string minute, int userId) => $"{_prefix}stats:{minute}:us:{userId}";

    private static IEnumerable<string> EachMinuteBucket(DateTime from, DateTime to)
    {
        var start = new DateTime(from.Year, from.Month, from.Day, from.Hour, from.Minute, 0, DateTimeKind.Utc);
        var end = new DateTime(to.Year, to.Month, to.Day, to.Hour, to.Minute, 0, DateTimeKind.Utc);
        if (end < start)
            yield break;

        for (var cursor = start; cursor <= end; cursor = cursor.AddMinutes(1))
            yield return FormatMinuteBucket(cursor);
    }

    private static string FormatMinuteBucket(DateTime utc) =>
        utc.ToString("yyyyMMddHHmm");

    private static DateTime ParseMinuteBucket(string bucket) =>
        DateTime.ParseExact(bucket, "yyyyMMddHHmm", null, System.Globalization.DateTimeStyles.AssumeUniversal);

    private static GlobalCallStats ParseGlobalHash(HashEntry[] entries)
    {
        long total = 0, success = 0, fail = 0, unauthorized = 0, latency = 0;
        foreach (var entry in entries)
        {
            if (!long.TryParse(entry.Value.ToString(), out var value))
                continue;

            switch (entry.Name.ToString())
            {
                case "t": total = value; break;
                case "ok": success = value; break;
                case "fail": fail = value; break;
                case "401": unauthorized = value; break;
                case "ms": latency = value; break;
            }
        }

        return new GlobalCallStats
        {
            Total = (int)total,
            Success = (int)success,
            Fail = (int)fail,
            Unauthorized = (int)unauthorized,
            LatencySumMs = latency
        };
    }

    private static Dictionary<int, EntityCallStats> ParseEntityHash(HashEntry[] entries)
    {
        var totals = new Dictionary<int, long>();
        var fails = new Dictionary<int, long>();
        var latency = new Dictionary<int, long>();

        foreach (var entry in entries)
        {
            var name = entry.Name.ToString();
            var separator = name.IndexOf(':');
            if (separator <= 0 || !int.TryParse(name[..separator], out var id))
                continue;

            if (!long.TryParse(entry.Value.ToString(), out var value))
                continue;

            var metric = name[(separator + 1)..];
            switch (metric)
            {
                case "t":
                    totals[id] = value;
                    break;
                case "f":
                    fails[id] = value;
                    break;
                case "ms":
                    latency[id] = value;
                    break;
            }
        }

        var result = new Dictionary<int, EntityCallStats>();
        foreach (var id in totals.Keys)
        {
            result[id] = new EntityCallStats
            {
                Total = (int)totals[id],
                Fail = fails.TryGetValue(id, out var fail) ? (int)fail : 0,
                LatencySumMs = latency.TryGetValue(id, out var ms) ? ms : 0
            };
        }

        return result;
    }
}
