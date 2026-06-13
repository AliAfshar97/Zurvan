using System.ComponentModel.DataAnnotations;

namespace Zurvan.ViewModels.Admin;

public class UserFormViewModel
{
    public int Id { get; set; }

    [Required, Display(Name = "Username")]
    public string UserName { get; set; } = string.Empty;

    [Display(Name = "Password")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public string? Name { get; set; }
    public string? FullName { get; set; }
    public string? Organ { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public bool IsActive { get; set; } = true;
}
