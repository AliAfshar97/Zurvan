namespace EsbOne.Entities;

public class Service
{
    public int Id { get; set; }

    public string Name { get; set; }        // users
    public string DisplayName { get; set; }
    public string Version { get; set; }
    public string TargetUrl { get; set; }

    public bool IsActive { get; set; }
    public ServiceSecurityScheme? ServiceSecurityScheme { get; set; }
    public bool RequiresSubscription { get; set; } = true;
    public ICollection<ServiceEndpoint> Endpoints { get; set; }
    public ICollection<Document> Document { get; set; }
    public ICollection<Contact> Contacts { get; set; }
}