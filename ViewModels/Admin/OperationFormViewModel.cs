using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Zurvan.ViewModels.Admin;

public class OperationFormViewModel
{
    public int Id { get; set; }
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;

    [Required]
    public string Path { get; set; } = string.Empty;

    [Required, Display(Name = "HTTP Method")]
    public string HttpMethod { get; set; } = "GET";

    public string? Summary { get; set; }
    public string? Description { get; set; }
    public int Priority { get; set; }
    public int TimeOut { get; set; }
    public string? RequestBody { get; set; }
    public string? RequestType { get; set; }
    public string? ResponseBody { get; set; }

    public List<SelectListItem> HttpMethodOptions { get; set; } =
    [
        new("GET", "GET"),
        new("POST", "POST"),
        new("PUT", "PUT"),
        new("PATCH", "PATCH"),
        new("DELETE", "DELETE")
    ];
}
