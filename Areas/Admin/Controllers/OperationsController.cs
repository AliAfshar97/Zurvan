using Microsoft.AspNetCore.Mvc;
using Zurvan.Cache;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.Service.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class OperationsController(
    ServiceAdminRepository repository,
    RedisCacheService cache) : Controller
{
    public async Task<IActionResult> Create(int serviceId)
    {
        var service = await repository.GetByIdAsync(serviceId);
        if (service is null) return NotFound();

        return View(new OperationFormViewModel
        {
            ServiceId = serviceId,
            ServiceName = $"{service.DisplayName} ({service.Name}/{service.Version})"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(OperationFormViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var service = await repository.GetByIdAsync(model.ServiceId);
        if (service is null) return NotFound();

        var operation = MapToEntity(model);
        await repository.CreateOperationAsync(operation);
        await ServiceCacheHelper.InvalidateAsync(cache, service);

        return RedirectToAction("Details", "Services", new { id = model.ServiceId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var operation = await repository.GetOperationAsync(id);
        if (operation is null) return NotFound();

        var service = await repository.GetByIdAsync(operation.ServiceId);
        ViewBag.Operation = operation;
        return View(MapToViewModel(operation, service?.DisplayName ?? ""));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, OperationFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);

        var operation = await repository.GetOperationAsync(id);
        if (operation is null) return NotFound();

        ApplyForm(operation, model);
        await repository.UpdateOperationAsync(operation);

        var service = await repository.GetByIdAsync(operation.ServiceId);
        if (service is not null)
            await ServiceCacheHelper.InvalidateAsync(cache, service);

        return RedirectToAction("Details", "Services", new { id = operation.ServiceId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var operation = await repository.GetOperationAsync(id);
        if (operation is null) return NotFound();
        return View(operation);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var operation = await repository.GetOperationAsync(id);
        if (operation is null) return NotFound();

        var serviceId = operation.ServiceId;
        var service = await repository.GetByIdAsync(serviceId);

        await repository.DeleteOperationAsync(id);
        if (service is not null)
            await ServiceCacheHelper.InvalidateAsync(cache, service);

        return RedirectToAction("Details", "Services", new { id = serviceId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddHeader(int operationId, string name, string value, string? description)
    {
        var operation = await repository.GetOperationAsync(operationId);
        if (operation is null) return NotFound();

        await repository.AddHeaderAsync(new Header
        {
            OperationId = operationId,
            Name = name,
            Value = value,
            Description = description
        });

        var service = await repository.GetByIdAsync(operation.ServiceId);
        if (service is not null)
            await ServiceCacheHelper.InvalidateAsync(cache, service);

        return RedirectToAction("Edit", new { id = operationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteHeader(int headerId, int operationId)
    {
        var operation = await repository.GetOperationAsync(operationId);
        await repository.DeleteHeaderAsync(headerId);

        if (operation is not null)
        {
            var service = await repository.GetByIdAsync(operation.ServiceId);
            if (service is not null)
                await ServiceCacheHelper.InvalidateAsync(cache, service);
        }

        return RedirectToAction("Edit", new { id = operationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddParameter(int operationId, string name, string paramIn, bool required,
        string? type, string? format, string? description, string? defaultValue)
    {
        var operation = await repository.GetOperationAsync(operationId);
        if (operation is null) return NotFound();

        await repository.AddParameterAsync(new OperationParameter
        {
            OperationId = operationId,
            Name = name,
            In = paramIn,
            Required = required,
            Type = type,
            Format = format,
            Description = description,
            DefaultValue = defaultValue
        });

        var service = await repository.GetByIdAsync(operation.ServiceId);
        if (service is not null)
            await ServiceCacheHelper.InvalidateAsync(cache, service);

        return RedirectToAction("Edit", new { id = operationId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteParameter(int parameterId, int operationId)
    {
        var operation = await repository.GetOperationAsync(operationId);
        await repository.DeleteParameterAsync(parameterId);

        if (operation is not null)
        {
            var service = await repository.GetByIdAsync(operation.ServiceId);
            if (service is not null)
                await ServiceCacheHelper.InvalidateAsync(cache, service);
        }

        return RedirectToAction("Edit", new { id = operationId });
    }

    private static OperationFormViewModel MapToViewModel(Operation operation, string serviceName) => new()
    {
        Id = operation.Id,
        ServiceId = operation.ServiceId,
        ServiceName = serviceName,
        Path = operation.Path,
        HttpMethod = operation.HttpMethod,
        Summary = operation.Summary,
        Description = operation.Description,
        Priority = operation.Priority,
        TimeOut = operation.TimeOut,
        RequestBody = operation.RequestBody,
        RequestType = operation.RequestType,
        ResponseBody = operation.ResponseBody
    };

    private static Operation MapToEntity(OperationFormViewModel model) => ApplyForm(new Operation(), model);

    private static Operation ApplyForm(Operation operation, OperationFormViewModel model)
    {
        operation.ServiceId = model.ServiceId;
        operation.Path = model.Path.Trim();
        operation.HttpMethod = model.HttpMethod;
        operation.Summary = model.Summary;
        operation.Description = model.Description;
        operation.Priority = model.Priority;
        operation.TimeOut = model.TimeOut;
        operation.RequestBody = model.RequestBody;
        operation.RequestType = model.RequestType;
        operation.ResponseBody = model.ResponseBody;
        return operation;
    }
}
