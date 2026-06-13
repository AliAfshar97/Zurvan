using System.ComponentModel.DataAnnotations;

namespace Zurvan.ViewModels.Portal;

public class PortalLoginViewModel
{
    [Required]
    [Display(Name = "Username")]
    public string Username { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;
}
