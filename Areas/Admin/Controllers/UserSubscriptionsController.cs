using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Zurvan.Entities;
using Zurvan.Repository.Admin;
using Zurvan.ViewModels.Admin;

namespace Zurvan.Areas.Admin.Controllers;

[Area("Admin")]
public class UserSubscriptionsController(
    SubscriptionAdminRepository subscriptionRepository,
    UserAdminRepository userRepository,
    ServiceAdminRepository serviceRepository) : AdminControllerBase
{
    public async Task<IActionResult> Index()
    {
        var subscriptions = await subscriptionRepository.GetUserSubscriptionsAsync();
        return View(subscriptions);
    }

    public async Task<IActionResult> Create()
    {
        return View(await BuildFormAsync(new UserSubscriptionFormViewModel()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserSubscriptionFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model));

        await subscriptionRepository.CreateUserSubscriptionAsync(new UserSubscription
        {
            UserId = model.UserId,
            ServiceId = model.ServiceId,
            SubscriptionSchemaId = model.SubscriptionSchemaId,
            ExpireDate = model.ExpireDate.ToUniversalTime(),
            Active = model.Active,
            Confirmed = model.Confirmed
        });

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var subscription = await subscriptionRepository.GetUserSubscriptionByIdAsync(id);
        if (subscription is null) return NotFound();

        return View(await BuildFormAsync(new UserSubscriptionFormViewModel
        {
            Id = subscription.Id,
            UserId = subscription.UserId,
            ServiceId = subscription.ServiceId,
            SubscriptionSchemaId = subscription.SubscriptionSchemaId,
            ExpireDate = subscription.ExpireDate,
            Active = subscription.Active,
            Confirmed = subscription.Confirmed
        }));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserSubscriptionFormViewModel model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid)
            return View(await BuildFormAsync(model));

        var subscription = await subscriptionRepository.GetUserSubscriptionByIdAsync(id);
        if (subscription is null) return NotFound();

        subscription.UserId = model.UserId;
        subscription.ServiceId = model.ServiceId;
        subscription.SubscriptionSchemaId = model.SubscriptionSchemaId;
        subscription.ExpireDate = model.ExpireDate.ToUniversalTime();
        subscription.Active = model.Active;
        subscription.Confirmed = model.Confirmed;

        await subscriptionRepository.UpdateUserSubscriptionAsync(subscription);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var subscription = await subscriptionRepository.GetUserSubscriptionByIdAsync(id);
        if (subscription is null) return NotFound();
        return View(subscription);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        await subscriptionRepository.DeleteUserSubscriptionAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task<UserSubscriptionFormViewModel> BuildFormAsync(UserSubscriptionFormViewModel model)
    {
        var users = await userRepository.GetAllAsync();
        var services = await serviceRepository.GetAllAsync();
        var schemas = await subscriptionRepository.GetSchemasAsync();

        model.UserOptions = users
            .Select(u => new SelectListItem(u.UserName, u.Id.ToString(), u.Id == model.UserId))
            .Prepend(new SelectListItem("-- None --", ""))
            .ToList();

        model.ServiceOptions = services
            .Select(s => new SelectListItem($"{s.DisplayName} ({s.Name}/{s.Version})", s.Id.ToString(),
                s.Id == model.ServiceId))
            .ToList();

        model.SchemaOptions = schemas
            .Select(s => new SelectListItem(s.Name, s.Id.ToString(), s.Id == model.SubscriptionSchemaId))
            .ToList();

        return model;
    }
}
