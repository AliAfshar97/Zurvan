using System.ComponentModel.DataAnnotations;

namespace Zurvan.ViewModels.Admin;

public class SecuritySchemeFormViewModel
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Handler { get; set; } = string.Empty;

    [Required]
    public string Description { get; set; } = string.Empty;
}
