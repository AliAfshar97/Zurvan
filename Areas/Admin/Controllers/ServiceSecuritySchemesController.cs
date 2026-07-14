using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class ServiceSecuritySchemesController(SecurityAdminRepository repository) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveNav"] = "service-security";
        ViewBag.ServiceCounts = await repository.GetServiceCountsBySchemeAsync();
        return View(await repository.GetServiceSchemesAsync());
    }

    public async Task<IActionResult> Create()
    {
        ViewData["ActiveNav"] = "service-security";
        return View(await BuildFormAsync(new ServiceSecuritySchemeFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceSecuritySchemeFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewData["ActiveNav"] = "service-security";
            return View(await BuildFormAsync(model));
        }

        await repository.CreateServiceSchemeAsync(new ServiceSecurityScheme
        {
            SecuritySchemeId = model.SecuritySchemeId,
            ConfigJson = model.ConfigJson,
            IsActive = model.IsActive
        });

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var scheme = await repository.GetServiceSchemeByIdAsync(id);
        if (scheme is null) return NotFound();

        ViewData["ActiveNav"] = "service-security";
        return View(await BuildFormAsync(new ServiceSecuritySchemeFormViewModel
        {
            Id = scheme.Id,
            SecuritySchemeId = scheme.SecuritySchemeId,
            ConfigJson = scheme.ConfigJson,
            IsActive = scheme.IsActive
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceSecuritySchemeFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            ViewData["ActiveNav"] = "service-security";
            return View(await BuildFormAsync(model));
        }

        var scheme = await repository.GetServiceSchemeByIdAsync(id);
        if (scheme is null) return NotFound();

        scheme.SecuritySchemeId = model.SecuritySchemeId;
        scheme.ConfigJson = model.ConfigJson;
        scheme.IsActive = model.IsActive;

        await repository.UpdateServiceSchemeAsync(scheme);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var scheme = await repository.GetServiceSchemeByIdAsync(id);
        if (scheme is null) return NotFound();

        ViewData["ActiveNav"] = "service-security";
        ViewBag.LinkedServiceCount = await repository.CountServicesUsingSchemeAsync(id);
        return View(scheme);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await repository.CountServicesUsingSchemeAsync(id) > 0)
        {
            TempData["Error"] = "Cannot delete this binding while services are still using it. Unassign it from those services first.";
            return RedirectToAction(nameof(Delete), new { id });
        }

        await repository.DeleteServiceSchemeAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task<ServiceSecuritySchemeFormViewModel> BuildFormAsync(ServiceSecuritySchemeFormViewModel model)
    {
        var schemes = await repository.GetSchemesAsync();
        model.SchemeOptions = schemes
            .Select(s => new SelectListItem(s.Name, s.Id.ToString(), s.Id == model.SecuritySchemeId))
            .ToList();
        return model;
    }
}
