using Microsoft.AspNetCore.Mvc;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class SecuritySchemesController(SecurityAdminRepository repository) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        ViewData["ActiveNav"] = "security-schemes";
        var schemes = await repository.GetSchemesAsync();
        return View(schemes);
    }

    public IActionResult Create() => View(new SecuritySchemeFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SecuritySchemeFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        await repository.CreateSchemeAsync(new SecurityScheme
        {
            Name = model.Name.Trim(),
            Handler = model.Handler.Trim(),
            Description = model.Description.Trim()
        });

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var scheme = await repository.GetSchemeByIdAsync(id);
        if (scheme is null) return NotFound();

        return View(new SecuritySchemeFormViewModel
        {
            Id = scheme.Id,
            Name = scheme.Name,
            Handler = scheme.Handler,
            Description = scheme.Description
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SecuritySchemeFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var scheme = await repository.GetSchemeByIdAsync(id);
        if (scheme is null) return NotFound();

        scheme.Name = model.Name.Trim();
        scheme.Handler = model.Handler.Trim();
        scheme.Description = model.Description.Trim();

        await repository.UpdateSchemeAsync(scheme);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var scheme = await repository.GetSchemeByIdAsync(id);
        if (scheme is null) return NotFound();
        return View(scheme);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await repository.DeleteSchemeAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
