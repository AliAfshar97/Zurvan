namespace Zorvan.Entities;

public class ServiceSecurityScheme
{
    public int Id { get; set; }
    public SecurityScheme SecurityScheme { get; set; }
    public string? ConfigJson { get; set; }
    public bool IsActive { get; set; }
}