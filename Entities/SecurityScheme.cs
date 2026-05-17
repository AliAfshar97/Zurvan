namespace Zurvan.Entities;

public class SecurityScheme
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Handler { get; set; }
    public string Description { get; set; }
    
    //public bool IsActive { get; set; }
}