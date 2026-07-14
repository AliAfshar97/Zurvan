using Microsoft.AspNetCore.Mvc;
using NUlid;
using Zurvan.Auth;
using Zurvan.Cache;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.Security.PasswordHashing;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class UsersController(
    UserAdminRepository repository,
    IPasswordHasher passwordHasher,
    RedisCacheService cache) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var users = await repository.GetAllAsync();
        return View(users);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await repository.GetByIdAsync(id);
        if (user is null) return NotFound();
        ViewBag.AllRoles = await repository.GetAllRolesAsync();
        return View(user);
    }

    public IActionResult Create() => View(new UserFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "Password is required.");

        if (!ModelState.IsValid) return View(model);

        var user = new User
        {
            UserName = model.UserName.Trim(),
            Name = model.Name,
            FullName = model.FullName,
            Organ = model.Organ,
            Tel = model.Tel,
            Mobile = model.Mobile,
            IsActive = model.IsActive,
            PasswordHash = passwordHasher.Hash(model.Password!)
        };

        var created = await repository.CreateAsync(user);
        return RedirectToAction(nameof(Details), new { id = created.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var user = await repository.GetByIdAsync(id);
        if (user is null) return NotFound();

        return View(new UserFormViewModel
        {
            Id = user.Id,
            UserName = user.UserName,
            Name = user.Name,
            FullName = user.FullName,
            Organ = user.Organ,
            Tel = user.Tel,
            Mobile = user.Mobile,
            IsActive = user.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var user = await repository.GetByIdAsync(id);
        if (user is null) return NotFound();

        user.UserName = model.UserName.Trim();
        user.Name = model.Name;
        user.FullName = model.FullName;
        user.Organ = model.Organ;
        user.Tel = model.Tel;
        user.Mobile = model.Mobile;
        user.IsActive = model.IsActive;

        if (!string.IsNullOrWhiteSpace(model.Password))
            user.PasswordHash = passwordHasher.Hash(model.Password);

        await repository.UpdateAsync(user);
        await cache.RemoveAsync($"user-id:{user.Id}");

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var user = await repository.GetByIdAsync(id);
        if (user is null) return NotFound();
        return View(user);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var user = await repository.GetByIdAsync(id);
        if (user is null) return NotFound();

        await repository.DeleteAsync(id);
        await cache.RemoveAsync($"user-id:{id}");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateApiKey(int userId)
    {
        var user = await repository.GetByIdAsync(userId);
        if (user is null) return NotFound();

        var apiKey = new ApiKey
        {
            UserId = userId,
            Key = Ulid.NewUlid().ToString(),
            IsActive = true,
            ExpiresAt = DateTime.UtcNow.AddYears(1)
        };

        await repository.AddApiKeyAsync(apiKey);
        return RedirectToAction(nameof(Details), new { id = userId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeApiKey(int apiKeyId, int userId)
    {
        var user = await repository.GetByIdAsync(userId);
        var apiKey = user?.ApiKeys?.FirstOrDefault(k => k.Id == apiKeyId);

        await repository.DeleteApiKeyAsync(apiKeyId);
        await cache.RemoveAsync($"user-id:{userId}");

        if (apiKey is not null)
            await cache.RemoveAsync($"user-key:{apiKey.Key}");

        return RedirectToAction(nameof(Details), new { id = userId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(int userId, int roleId)
    {
        var role = await repository.GetRoleByIdAsync(roleId);
        if (role is not null && AdminAuthConstants.IsPrivilegedRole(role.Name))
            return Forbid();

        var user = await repository.GetByIdAsync(userId);
        if (user is null) return NotFound();

        await repository.AssignRoleAsync(userId, roleId);
        await cache.RemoveAsync($"user-id:{userId}");
        return RedirectToAction(nameof(Details), new { id = userId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveRole(int userId, int roleId)
    {
        var role = await repository.GetRoleByIdAsync(roleId);
        if (role is not null && AdminAuthConstants.IsPrivilegedRole(role.Name))
            return Forbid();

        var user = await repository.GetByIdAsync(userId);
        if (user is null) return NotFound();

        await repository.RemoveRoleAsync(userId, roleId);
        await cache.RemoveAsync($"user-id:{userId}");
        return RedirectToAction(nameof(Details), new { id = userId });
    }
}
