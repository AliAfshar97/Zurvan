using Microsoft.AspNetCore.Mvc;
using Zurvan.Service;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
[Route("Zurvan/admin/api/monitoring")]
[ApiController]
public class MonitoringApiController(AdminMonitoringService monitoring) : ControllerBase
{
    [HttpGet("live")]
    public async Task<IActionResult> Live()
    {
        return Ok(await monitoring.GetOperationsCenterAsync());
    }

    [HttpGet("stats")]
    public async Task<IActionResult> Stats()
    {
        return Ok(await monitoring.GetLiveStatsAsync());
    }

    [HttpGet("threats")]
    public async Task<IActionResult> Threats()
    {
        return Ok(await monitoring.GetThreatsAsync());
    }

    [HttpGet("health")]
    public async Task<IActionResult> Health()
    {
        return Ok(await monitoring.GetServiceHealthAsync());
    }

    [HttpGet("operations")]
    public async Task<IActionResult> Operations()
    {
        return Ok(await monitoring.GetOperationTrafficAsync());
    }
}
