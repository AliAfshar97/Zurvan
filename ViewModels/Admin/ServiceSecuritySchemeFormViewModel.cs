using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Zurvan.ViewModels.Admin;

public class ServiceSecuritySchemeFormViewModel
{
    public int Id { get; set; }

    [Required, Display(Name = "Security Scheme")]
    public int SecuritySchemeId { get; set; }

    [Display(Name = "Config JSON")]
    public string? ConfigJson { get; set; }

    public bool IsActive { get; set; } = true;

    public List<SelectListItem> SchemeOptions { get; set; } = [];
}
