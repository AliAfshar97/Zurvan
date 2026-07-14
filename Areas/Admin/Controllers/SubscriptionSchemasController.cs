using Microsoft.AspNetCore.Mvc;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class SubscriptionSchemasController(SubscriptionAdminRepository repository) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var schemas = await repository.GetSchemasAsync();
        return View(schemas);
    }

    public IActionResult Create() => View(new SubscriptionSchemaFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubscriptionSchemaFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        await repository.CreateSchemaAsync(new SubscriptionSchema
        {
            Name = model.Name.Trim(),
            Count = model.Count
        });

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var schema = await repository.GetSchemaByIdAsync(id);
        if (schema is null) return NotFound();

        return View(new SubscriptionSchemaFormViewModel
        {
            Id = schema.Id,
            Name = schema.Name,
            Count = schema.Count
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SubscriptionSchemaFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var schema = await repository.GetSchemaByIdAsync(id);
        if (schema is null) return NotFound();

        schema.Name = model.Name.Trim();
        schema.Count = model.Count;

        await repository.UpdateSchemaAsync(schema);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var schema = await repository.GetSchemaByIdAsync(id);
        if (schema is null) return NotFound();
        return View(schema);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await repository.DeleteSchemaAsync(id);
        return RedirectToAction(nameof(Index));
    }
}
