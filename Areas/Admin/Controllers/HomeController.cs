using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class HomeController(EsbDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var model = new DashboardViewModel
        {
            ServiceCount = await db.Services.CountAsync(),
            OperationCount = await db.Operations.CountAsync(),
            UserCount = await db.Users.CountAsync(),
            SubscriptionCount = await db.UserSubscriptions.CountAsync()
        };

        return View(model);
    }
}
