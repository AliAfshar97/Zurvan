namespace EsbOne.Entities;

public class Document
{
    public int Id { get; set; }
    public bool IsActive { get; set; } = true;
    public bool ShowInPortal { get; set; } = true;
    public string Type { get; set; }
    public string Version { get; set; }
    public byte[] Content { get; set; }
    public string Name { get; set; }
    public int ServiceId { get; set; }
    public Service Service { get; set; }
}