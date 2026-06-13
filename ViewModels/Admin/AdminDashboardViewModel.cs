namespace Zurvan.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int ServiceCount { get; set; }
    public int OperationCount { get; set; }
    public int UserCount { get; set; }
    public int SubscriptionCount { get; set; }
    public int CallsLastHour { get; set; }
    public int FailLastHour { get; set; }
    public double SuccessRateLastHour { get; set; }
    public int ThreatCount { get; set; }
    public int UnauthorizedLastHour { get; set; }
}
