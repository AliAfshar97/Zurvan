using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Zurvan.ViewModels.Admin;

public class UserSubscriptionFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "User")]
    public int? UserId { get; set; }

    [Required, Display(Name = "Service")]
    public int ServiceId { get; set; }

    [Required, Display(Name = "Plan")]
    public int SubscriptionSchemaId { get; set; }

    [Required, Display(Name = "Expire Date")]
    [DataType(DataType.Date)]
    public DateTime ExpireDate { get; set; } = DateTime.UtcNow.AddYears(1);

    public bool Active { get; set; } = true;
    public bool Confirmed { get; set; }

    public List<SelectListItem> UserOptions { get; set; } = [];
    public List<SelectListItem> ServiceOptions { get; set; } = [];
    public List<SelectListItem> SchemaOptions { get; set; } = [];
}
