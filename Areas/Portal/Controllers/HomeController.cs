using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zurvan.Auth;

namespace Zurvan.Areas.Portal.Controllers;

[Area("Portal")]
[AllowAnonymous]
public class HomeController : Controller
{
    public async Task<IActionResult> Index()
    {
        var auth = await HttpContext.AuthenticateAsync(PortalAuthConstants.Scheme);
        if (auth.Succeeded)
            return RedirectToAction("Index", "Dashboard");

        return View();
    }
}
