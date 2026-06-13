using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zurvan.Service;

namespace Zurvan.Areas.Portal.Controllers;

[Area("Portal")]
[Route("Zurvan/portal/api/usage")]
[Authorize(AuthenticationSchemes = CookieAuthenticationDefaults.AuthenticationScheme)]
[ApiController]
public class UsageApiController(PortalUsageService usageService) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await usageService.GetSummaryAsync(GetUserId(), from, to);
        return Ok(result);
    }

    [HttpGet("daily")]
    public async Task<IActionResult> Daily([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await usageService.GetDailyAsync(GetUserId(), from, to);
        return Ok(result);
    }

    [HttpGet("by-service")]
    public async Task<IActionResult> ByService([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await usageService.GetByServiceAsync(GetUserId(), from, to);
        return Ok(result);
    }

    [HttpGet("recent")]
    public async Task<IActionResult> Recent([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var result = await usageService.GetRecentCallsAsync(GetUserId(), page, pageSize);
        return Ok(result);
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var result = await usageService.GetDashboardAsync(GetUserId(), from, to);
        return Ok(result);
    }

    private int GetUserId() => int.Parse(User.FindFirstValue("id")!);
}
