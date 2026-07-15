using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zurvan.Auth;
using Zurvan.Security;
using Zurvan.Service;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class AccountController(
    AdminAuthService adminAuth,
    ICaptchaService captcha) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Login(string? returnUrl = null)
    {
        var auth = await HttpContext.AuthenticateAsync(AdminAuthConstants.Scheme);
        if (auth.Succeeded)
            return RedirectToLocal(returnUrl);

        ViewData["ReturnUrl"] = returnUrl;
        captcha.SetLoginViewData(ViewData);
        await captcha.PrepareAsync(HttpContext, ViewData);
        return View(new AdminLoginViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(AdminLoginViewModel model, string? returnUrl = null)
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

        var result = await adminAuth.SignInAsync(HttpContext, model.Username, model.Password);
        if (result.IsLockedOut)
        {
            ModelState.AddModelError(
                string.Empty,
                $"Too many failed attempts. Try again in {result.LockoutMinutes} minutes.");
            await captcha.PrepareAsync(HttpContext, ViewData);
            return View(model);
        }

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid username or password.");
            await captcha.PrepareAsync(HttpContext, ViewData);
            return View(model);
        }

        return RedirectToLocal(returnUrl);
    }

    [Authorize(AuthenticationSchemes = AdminAuthConstants.Scheme, Policy = AdminAuthConstants.Policy)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await adminAuth.SignOutAsync(HttpContext);
        return RedirectToAction(nameof(Login));
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home", new { area = "Admin" });
    }
}
