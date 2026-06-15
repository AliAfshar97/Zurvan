namespace Zurvan.Entities;

public class ServiceCallDailySummary
{
    public long Id { get; set; }

    public int UserId { get; set; }
    public int? ServiceId { get; set; }
    public DateOnly Date { get; set; }

    public int TotalCalls { get; set; }
    public int SuccessCount { get; set; }
    public int FailCount { get; set; }
    public int AvgElapsedMs { get; set; }
    public long MaxElapsedMs { get; set; }
}
