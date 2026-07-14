using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Dto.Admin;
using Zurvan.Service;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class MonitoringController(AdminMonitoringService monitoring, EsbDbContext db) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveNav"] = "operations";
        return View(await monitoring.GetOperationsCenterAsync());
    }

    public async Task<IActionResult> Threats()
    {
        ViewData["ActiveNav"] = "threats";
        return View(await monitoring.GetThreatsAsync());
    }

    public async Task<IActionResult> ServiceHealth()
    {
        ViewData["ActiveNav"] = "health";
        return View(await monitoring.GetServiceHealthAsync());
    }

    public async Task<IActionResult> Operations()
    {
        ViewData["ActiveNav"] = "operation-traffic";
        return View(await monitoring.GetOperationTrafficAsync());
    }

    public async Task<IActionResult> ServiceCalls(
        string? outcome, int? serviceId, int? userId, int? statusCode, string? search,
        DateTime? from, DateTime? to, int page = 1)
    {
        ViewData["ActiveNav"] = "service-calls";

        var filter = new ServiceCallFilter
        {
            Outcome = outcome,
            ServiceId = serviceId,
            UserId = userId,
            StatusCode = statusCode,
            Search = search,
            From = from,
            To = to
        };

        ViewBag.Services = await db.Services.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Version })
            .ToListAsync();

        ViewBag.Filter = filter;
        return View(await monitoring.GetServiceCallsAsync(filter, page));
    }

    public async Task<IActionResult> AuditLogs(
        string? entityType, string? action, string? source, string? search,
        DateTime? from, DateTime? to, int page = 1)
    {
        ViewData["ActiveNav"] = "audit-logs";

        var filter = new AuditLogFilter
        {
            EntityType = entityType,
            Action = action,
            Source = source,
            Search = search,
            From = from,
            To = to
        };

        ViewBag.Filter = filter;
        return View(await monitoring.GetAuditLogsAsync(filter, page));
    }
}
