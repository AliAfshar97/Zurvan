using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Service;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class HomeController(EsbDbContext db, AdminMonitoringService monitoring) : Controller
{
    // TODO: We should add authentication and authorization in the next version
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveNav"] = "dashboard";
        var live = await monitoring.GetLiveStatsAsync();
        var threats = await monitoring.GetThreatsAsync();

        var model = new AdminDashboardViewModel
        {
            ServiceCount = await db.Services.CountAsync(),
            OperationCount = await db.Operations.CountAsync(),
            UserCount = await db.Users.CountAsync(),
            SubscriptionCount = await db.UserSubscriptions.CountAsync(),
            CallsLastHour = live.CallsLastHour,
            FailLastHour = live.FailLastHour,
            SuccessRateLastHour = live.SuccessRateLastHour,
            ThreatCount = threats.Count,
            UnauthorizedLastHour = live.UnauthorizedLastHour
        };

        return View(model);
    }
}
