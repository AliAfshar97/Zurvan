namespace Zorvan.Entities;

public class User
{
    public int Id { get; set; }

    public string? Name { get; set; }
    public string? FullName { get; set; }
    public string UserName { get; set; }
    //public string Password { get; set; }
    public string? Organ { get; set; }
    public string? Tel { get; set; }
    public string? Mobile { get; set; }
    public bool IsActive { get; set; } = true;
    public string PasswordHash { get; set; }
    public ICollection<UserRole> UserRoles { get; set; }
    public ICollection<ApiKey> ApiKeys { get; set; }
    public ICollection<UserSubscription> UserSubscriptions { get; set; }
}