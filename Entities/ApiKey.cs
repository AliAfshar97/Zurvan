using EsbOne.Entities.Base;

namespace EsbOne.Entities
{
    public class ApiKey //:RequireExpire
    {
        public int Id { get; set; }

        public string Key { get; set; }

        public int UserId { get; set; }
        public User User { get; set; }

        public bool IsActive { get; set; }
    }
}
