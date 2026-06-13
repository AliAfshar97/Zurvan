using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class ServiceSecuritySchemesController(SecurityAdminRepository repository) : Controller
{
    public async Task<IActionResult> Index()
    {
        var schemes = await repository.GetServiceSchemesAsync();
        return View(schemes);
    }

    public async Task<IActionResult> Create()
    {
        return View(await BuildFormAsync(new ServiceSecuritySchemeFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceSecuritySchemeFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model));

        await repository.CreateServiceSchemeAsync(new ServiceSecurityScheme
        {
            SecuritySchemeId = model.SecuritySchemeId,
            ConfigJson = model.ConfigJson,
            IsActive = model.IsActive
        });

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
