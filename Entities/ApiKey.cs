using Zurvan.Entities.Base;

namespace Zurvan.Entities
{
    public class ApiKey :RequireExpire
    {
        public int Id { get; set; }

        public string Key { get; set; }

        public int UserId { get; set; }

        public bool IsActive { get; set; }
    }
}
