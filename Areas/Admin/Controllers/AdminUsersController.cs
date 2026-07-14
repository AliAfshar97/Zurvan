using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Zurvan.Auth;
using Zurvan.Cache;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.Security.PasswordHashing;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(AuthenticationSchemes = AdminAuthConstants.Scheme, Policy = AdminAuthConstants.SuperAdminPolicy)]
public class AdminUsersController(
    UserAdminRepository repository,
    IPasswordHasher passwordHasher,
    RedisCacheService cache) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveNav"] = "admin-users";
        ViewBag.AdminRoleId = (await repository.GetRoleByNameAsync(AdminAuthConstants.AdminRole))?.Id;
        ViewBag.Candidates = await repository.GetActiveUsersWithoutRoleAsync(AdminAuthConstants.AdminRole);

        var admins = await repository.GetUsersWithRoleAsync(AdminAuthConstants.AdminRole);
        return View(admins);
    }

    public IActionResult Create()
    {
        ViewData["ActiveNav"] = "admin-users";
        return View(new AdminUserFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AdminUserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Password is required.");

        if (!ModelState.IsValid)
        {
            ViewData["ActiveNav"] = "admin-users";
            return View(model);
        }

        var adminRole = await repository.GetRoleByNameAsync(AdminAuthConstants.AdminRole);
        if (adminRole is null)
            return NotFound();

        var user = new User
        {
            UserName = model.UserName.Trim(),
            Name = model.Name,
            FullName = model.FullName,
            IsActive = model.IsActive,
            PasswordHash = passwordHasher.Hash(model.Password!)
        };

        var created = await repository.CreateAsync(user);
        await repository.AssignRoleAsync(created.Id, adminRole.Id);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GrantAdmin(int userId)
    {
        var user = await repository.GetByIdAsync(userId);
        if (user is null || !user.IsActive)
            return NotFound();

        var adminRole = await repository.GetRoleByNameAsync(AdminAuthConstants.AdminRole);
        if (adminRole is null)
            return NotFound();

        await repository.AssignRoleAsync(userId, adminRole.Id);
        await cache.RemoveAsync($"user-id:{userId}");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeAdmin(int userId)
    {
        var user = await repository.GetByIdAsync(userId);
        if (user is null)
            return NotFound();

        if (user.UserRoles.Any(ur =>
                ur.Role.Name.Equals(AdminAuthConstants.SuperAdminRole, StringComparison.OrdinalIgnoreCase)))
        {
            TempData["Error"] = "SuperAdmin accounts cannot be changed from this page.";
            return RedirectToAction(nameof(Index));
        }

        var adminRole = await repository.GetRoleByNameAsync(AdminAuthConstants.AdminRole);
        if (adminRole is null)
            return NotFound();

        await repository.RemoveRoleAsync(userId, adminRole.Id);
        await cache.RemoveAsync($"user-id:{userId}");
        return RedirectToAction(nameof(Index));
    }
}
