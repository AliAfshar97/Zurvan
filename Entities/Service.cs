namespace Zurvan.Entities;

public class Service
{
    public int Id { get; set; }

    public string Name { get; set; }        // users
    public string DisplayName { get; set; }
    public string Version { get; set; }
    public string TargetUrl { get; set; }
    public string? Protocol { get; set; }
    public string? Type { get; set; }
    public bool IsActive { get; set; } = true;
    public bool Visible { get; set; } = true;
    public bool? Tag { get; set; }
    
    public int? ServiceSecuritySchemeId { get; set; }
    public ServiceSecurityScheme? ServiceSecurityScheme { get; set; }
    public bool RequiresSubscription { get; set; } = true;
    public ICollection<Operation> Operations { get; set; }
    public ICollection<Document> Document { get; set; }
    public ICollection<Contact> Contacts { get; set; }
}