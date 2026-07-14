using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Zurvan.Cache;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.Service.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class ServicesController(
    ServiceAdminRepository repository,
    SecurityAdminRepository securityRepository,
    RedisCacheService cache) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var services = await repository.GetAllAsync();
        return View(services);
    }

    public async Task<IActionResult> Details(int id)
    {
        var service = await repository.GetByIdAsync(id);
        if (service is null) return NotFound();
        return View(service);
    }

    public async Task<IActionResult> Create()
    {
        return View(await BuildFormAsync(new ServiceFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServiceFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model));

        var service = MapToEntity(model);
        var created = await repository.CreateAsync(service);
        await ServiceCacheHelper.InvalidateListAsync(cache);

        return RedirectToAction(nameof(Details), new { id = created.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var service = await repository.GetByIdAsync(id);
        if (service is null) return NotFound();

        return View(await BuildFormAsync(MapToViewModel(service)));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServiceFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model));

        var existing = await repository.GetByIdAsync(id);
        if (existing is null) return NotFound();

        var oldName = existing.Name;
        var oldVersion = existing.Version;

        ApplyForm(existing, model);
        await repository.UpdateAsync(existing);

        await cache.RemoveAsync($"service:{oldName.ToLowerInvariant()}:{oldVersion.ToLowerInvariant()}");
        await ServiceCacheHelper.InvalidateAsync(cache, existing);

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var service = await repository.GetByIdAsync(id);
        if (service is null) return NotFound();
        return View(service);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var service = await repository.GetByIdAsync(id);
        if (service is null) return NotFound();

        await repository.DeleteAsync(id);
        await ServiceCacheHelper.InvalidateAsync(cache, service);

        return RedirectToAction(nameof(Index));
    }

    private async Task<ServiceFormViewModel> BuildFormAsync(ServiceFormViewModel model)
    {
        var schemes = await securityRepository.GetServiceSchemesAsync();
        model.SecuritySchemeOptions = schemes
            .Select(s => new SelectListItem(
                $"{s.SecurityScheme.Name} (#{s.Id})",
                s.Id.ToString(),
                s.Id == model.ServiceSecuritySchemeId))
            .Prepend(new SelectListItem("-- None --", ""))
            .ToList();
        return model;
    }

    private static ServiceFormViewModel MapToViewModel(Entities.Service service) => new()
    {
        Id = service.Id,
        Name = service.Name,
        DisplayName = service.DisplayName,
        Version = service.Version,
        TargetUrl = service.TargetUrl,
        Protocol = service.Protocol,
        Type = service.Type,
        IsActive = service.IsActive,
        Visible = service.Visible,
        Tag = service.Tag,
        RequiresSubscription = service.RequiresSubscription,
        ServiceSecuritySchemeId = service.ServiceSecuritySchemeId
    };

    private static Entities.Service MapToEntity(ServiceFormViewModel model) => ApplyForm(new Entities.Service(), model);

    private static Entities.Service ApplyForm(Entities.Service service, ServiceFormViewModel model)
    {
        service.Name = model.Name.Trim();
        service.DisplayName = model.DisplayName.Trim();
        service.Version = model.Version.Trim();
        service.TargetUrl = model.TargetUrl.Trim();
        service.Protocol = model.Protocol;
        service.Type = model.Type;
        service.IsActive = model.IsActive;
        service.Visible = model.Visible;
        service.Tag = model.Tag;
        service.RequiresSubscription = model.RequiresSubscription;
        service.ServiceSecuritySchemeId = model.ServiceSecuritySchemeId;
        return service;
    }
}
