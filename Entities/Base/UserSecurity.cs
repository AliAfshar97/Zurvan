using System.ComponentModel.DataAnnotations;

namespace EsbOne.Entities.Base
{

    public class RequireUserSecurity
    {
        public DateTime? LastLoginAt { get; set; }
        public DateTime? LastFailedLoginAt { get; set; }
        public int FailedLoginCount { get; set; } = 0;
    }

    public class RequireLock
    {
        public bool IsLocked { get; set; } = false;
        public DateTime? LockedUntil { get; set; }
    }

    public class RequireVersion
    {
        [Timestamp]
        public byte[] RowVersion { get; set; }
    }

    public class RequireExpire
    {
        public DateTime? ExpiresAt { get; set; }
    }

    public class RequireAudit
    {
        public DateTime CreatedAt { get; set; }
        public int CreatedBy { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public int? UpdatedBy { get; set; }
        public DateTime? DeletedAt { get; set; }
        public int? DeletedBy { get; set; }
        public bool IsDeleted { get; set; } = false;
    }
}
