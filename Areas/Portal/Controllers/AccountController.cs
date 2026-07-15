using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zurvan.Auth;
using Zurvan.Repository;
using Zurvan.Security;
using Zurvan.Security.PasswordHashing;
using Zurvan.ViewModels.Portal;

namespace Zurvan.Areas.Portal.Controllers;

[Area("Portal")]
public class AccountController(
    UserRepository userRepository,
    IPasswordHasher passwordHasher,
    ICaptchaService captcha) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        var auth = await HttpContext.AuthenticateAsync(PortalAuthConstants.Scheme);
        if (auth.Succeeded)
            return RedirectToLocal(returnUrl);

        ViewData["ReturnUrl"] = returnUrl;
        captcha.SetLoginViewData(ViewData);
        await captcha.PrepareAsync(HttpContext, ViewData);
        return View(new PortalLoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(PortalLoginViewModel model, string? returnUrl = null)
    {
        captcha.SetLoginViewData(ViewData);

        if (!ModelState.IsValid)
        {
            await captcha.PrepareAsync(HttpContext, ViewData);
            return View(model);
        }

        if (!await captcha.ValidateAsync(HttpContext.Request))
        {
            ModelState.AddModelError("Captcha", "Please complete the CAPTCHA verification.");
            await captcha.PrepareAsync(HttpContext, ViewData);
            return View(model);
        }

        var user = await userRepository.GetUserByUsername(model.Username);
        if (user is null || !user.IsActive || !passwordHasher.Verify(model.Password, user.PasswordHash))
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            await captcha.PrepareAsync(HttpContext, ViewData);
            return View(model);
        }

        var claims = new List<Claim>
        {
            new("id", user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new("display_name", user.Name ?? user.FullName ?? user.UserName)
        };

        var identity = new ClaimsIdentity(claims, PortalAuthConstants.Scheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            PortalAuthConstants.Scheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8)
            });

        return RedirectToLocal(returnUrl);
    }

    [Authorize(AuthenticationSchemes = PortalAuthConstants.Scheme)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(PortalAuthConstants.Scheme);
        return RedirectToAction(nameof(Login));
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Dashboard", new { area = "Portal" });
    }
}
