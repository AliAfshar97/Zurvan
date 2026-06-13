using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zurvan.Dto.Portal;
using Zurvan.Service;

namespace Zurvan.Areas.Portal.Controllers;

[Area("Portal")]
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
public class DashboardController(PortalUsageService usageService) : Controller
{
    public async Task<IActionResult> Index(DateTime? from, DateTime? to)
    {
        var userId = GetUserId();
        var dashboard = await usageService.GetDashboardAsync(userId, from, to);
        ViewData["From"] = dashboard.Summary.From.ToString("yyyy-MM-dd");
        ViewData["To"] = dashboard.Summary.To.AddDays(-1).ToString("yyyy-MM-dd");
        return View(dashboard);
    }

    private int GetUserId() => int.Parse(User.FindFirstValue("id")!);
}
