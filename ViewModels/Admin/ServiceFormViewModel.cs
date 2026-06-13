using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Zurvan.ViewModels.Admin;

public class ServiceFormViewModel
{
    public int Id { get; set; }

    [Required, Display(Name = "Service Name")]
    public string Name { get; set; } = string.Empty;

    [Required, Display(Name = "Display Name")]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    public string Version { get; set; } = "v1";

    [Required, Display(Name = "Target URL")]
    [Url]
    public string TargetUrl { get; set; } = string.Empty;

    public string? Protocol { get; set; }
    public string? Type { get; set; }
    public bool IsActive { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool? Tag { get; set; }
    public bool RequiresSubscription { get; set; } = true;

    [Display(Name = "Security Scheme")]
    public int? ServiceSecuritySchemeId { get; set; }

    public List<SelectListItem> SecuritySchemeOptions { get; set; } = [];
}
