namespace Zorvan.Entities;

//public class Subscription
//{
//    public int Id { get; set; }

//    public int UserId { get; set; }
//    public bool IsActive { get; set; } = true;
//    public User User { get; set; }

//    public int ServiceId { get; set; }
//    public Service Service { get; set; }
//}


public class SubscriptionSchema
{
    public int Id { get; set; }

    public string Name { get; set; }
    public Int64 Count { get; set; }

}