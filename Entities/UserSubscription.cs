namespace Zurvan.Entities;

public class UserSubscription
{
    public int Id { get; set; }
    public int? UserId { get; set; }
    public User? User { get; set; }
    public int ServiceId { get; set; }
    public Service Service { get; set; }
    public int SubscriptionSchemaId { get; set; }
    public SubscriptionSchema SubscriptionSchema { get; set; }
    public DateTime ExpireDate { get; set; }
    public bool Active { get; set; }
    public bool Confirmed { get; set; }

}