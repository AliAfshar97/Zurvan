using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Options;
using Zurvan.Cache;
using Zurvan.Config;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.Service.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class OperationsController(
    ServiceAdminRepository repository,
    RedisCacheService cache,
    IOptions<AppSettings> options) : AdminControllerBase
{
    private readonly AppSettings _settings = options.Value;

    public async Task<IActionResult> Index()
    {
        ViewData["ActiveNav"] = "operations-mgmt";
        var operations = await repository.GetAllOperationsAsync();
        var baseUrl = BuildGatewayBaseUrl();

        var model = operations.Select(op => new OperationListItemViewModel
        {
            Id = op.Id,
            ServiceId = op.ServiceId,
            ServiceDisplayName = op.Service?.DisplayName ?? op.Service?.Name ?? "-",
            ServiceName = op.Service?.Name ?? "-",
            ServiceVersion = op.Service?.Version ?? "-",
            HttpMethod = op.HttpMethod,
            Path = op.Path,
            Summary = op.Summary,
            Priority = op.Priority,
            TimeOut = op.Timeout,
            GatewayUrl = BuildGatewayCallUrl(baseUrl, op.Service?.Name ?? "", op.Service?.Version ?? "", op.Path)
        }).ToList();

        ViewBag.Services = await repository.GetAllAsync();
        return View(model);
    }

    public async Task<IActionResult> Details(int id)
    {
        ViewData["ActiveNav"] = "operations-mgmt";
        var operation = await repository.GetOperationWithServiceAsync(id);
        if (operation is null || operation.Service is null) return NotFound();

        var baseUrl = BuildGatewayBaseUrl();
        var model = new OperationTestViewModel
        {
            Operation = MapToViewModel(operation, operation.Service.DisplayName),
            ServiceName = operation.Service.Name,
            ServiceVersion = operation.Service.Version,
            ServiceDisplayName = operation.Service.DisplayName,
            TargetUrl = operation.Service.TargetUrl,
            GatewayBaseUrl = baseUrl,
            GatewayCallUrl = BuildGatewayCallUrl(baseUrl, operation.Service.Name, operation.Service.Version, operation.Path),
            TokenUrl = $"{baseUrl}/Zurvan/auth/token"
        };

        return View(model);
    }

    public async Task<IActionResult> Create(int? serviceId)
    {
        ViewData["ActiveNav"] = "operations-mgmt";

        if (!serviceId.HasValue)
        {
            ViewBag.Services = (await repository.GetAllAsync())
                .Select(s => new SelectListItem($"{s.DisplayName} ({s.Name}/{s.Version})", s.Id.ToString()))
                .ToList();
            return View("SelectService");
        }

        var service = await repository.GetByIdAsync(serviceId.Value);
        if (service is null) return NotFound();

        return View(new OperationFormViewModel
        {
            ServiceId = serviceId.Value,
            ServiceName = $"{service.DisplayName} ({service.Name}/{service.Version})",
            Path = "/api/",
            HttpMethod = "GET",
            TimeOut = 30,
            Priority = 0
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

        return RedirectToAction(nameof(Details), new { id = operation.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        ViewData["ActiveNav"] = "operations-mgmt";
        var operation = await repository.GetOperationAsync(id);
        if (operation is null) return NotFound();

        var service = await repository.GetByIdAsync(operation.ServiceId);
        ViewBag.Operation = operation;
        ViewBag.GatewayCallUrl = service is null
            ? ""
            : BuildGatewayCallUrl(BuildGatewayBaseUrl(), service.Name, service.Version, operation.Path);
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

        return RedirectToAction(nameof(Details), new { id = operation.Id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        ViewData["ActiveNav"] = "operations-mgmt";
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

        return RedirectToAction(nameof(Index));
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

        return RedirectToAction(nameof(Edit), new { id = operationId });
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

        return RedirectToAction(nameof(Edit), new { id = operationId });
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

        return RedirectToAction(nameof(Edit), new { id = operationId });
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

        return RedirectToAction(nameof(Edit), new { id = operationId });
    }

    private string BuildGatewayBaseUrl()
    {
        var port = _settings.Gateway.Listener.Port;
        return $"http://localhost:{port}";
    }

    private static string BuildGatewayCallUrl(string baseUrl, string serviceName, string version, string path)
    {
        var cleanPath = path.StartsWith('/') ? path : "/" + path;
        return $"{baseUrl}/{serviceName}/{version}{cleanPath}";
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
        TimeOut = operation.Timeout,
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
        operation.Description = operation.Description;
        operation.Priority = model.Priority;
        operation.Timeout = model.TimeOut;
        operation.RequestBody = model.RequestBody;
        operation.RequestType = model.RequestType;
        operation.ResponseBody = model.ResponseBody;
        return operation;
    }
}
