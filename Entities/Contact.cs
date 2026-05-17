namespace Zorvan.Entities;

public class Contact
{
    public int Id { get; set; }
    public bool IsActive { get; set; } = true;
    public string Organ { get; set; }
    public string Phone { get; set; }
    public string Mobile { get; set; }
    public string FullName { get; set; }
    public int ServiceId { get; set; }
    public Service Service { get; set; }
}