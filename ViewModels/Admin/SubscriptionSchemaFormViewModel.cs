using System.ComponentModel.DataAnnotations;

namespace Zurvan.ViewModels.Admin;

public class SubscriptionSchemaFormViewModel
{
    public int Id { get; set; }

    [Required]
    public string Name { get; set; } = string.Empty;

    [Required]
    public long Count { get; set; }
}
