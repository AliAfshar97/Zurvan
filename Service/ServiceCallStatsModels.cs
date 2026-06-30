namespace Zurvan.Service;

public sealed class GlobalCallStats
{
    public int Total { get; set; }
    public int Success { get; set; }
    public int Fail { get; set; }
    public int Unauthorized { get; set; }
    public long LatencySumMs { get; set; }

    public int AvgLatencyMs => Total == 0 ? 0 : (int)(LatencySumMs / Total);

    public void Add(GlobalCallStats other)
    {
        Total += other.Total;
        Success += other.Success;
        Fail += other.Fail;
        Unauthorized += other.Unauthorized;
        LatencySumMs += other.LatencySumMs;
    }
}

public sealed class EntityCallStats
{
    public int Total { get; set; }
    public int Fail { get; set; }
    public long LatencySumMs { get; set; }
    public DateTime? LastCallAt { get; set; }

    public int AvgLatencyMs => Total == 0 ? 0 : (int)(LatencySumMs / Total);

    public double FailRate => Total == 0 ? 0 : Math.Round(Fail * 100.0 / Total, 1);
}

public sealed class UserServiceCallStats
{
    public int Total { get; set; }
    public int Fail { get; set; }
    public long LatencySumMs { get; set; }

    public int AvgLatencyMs => Total == 0 ? 0 : (int)(LatencySumMs / Total);
}
