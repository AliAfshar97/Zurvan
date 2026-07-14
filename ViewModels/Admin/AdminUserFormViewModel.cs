using System.ComponentModel.DataAnnotations;

namespace Zurvan.ViewModels.Admin;

public class AdminUserFormViewModel
{
    [Required, Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    [Required, Display(Name = "Password")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public string? Name { get; set; }
    public string? FullName { get; set; }
    public bool IsActive { get; set; } = true;
}
