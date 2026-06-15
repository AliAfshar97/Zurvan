using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Zurvan.Entities;
using Zurvan.Entities.Base;

namespace Zurvan.Audit;

public static class AuditChangeTracker
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = false
    };

    public static IReadOnlyList<AuditLog> CreateEntries(
        IEnumerable<EntityEntry> entries,
        AuditUserInfo user)
    {
        var logs = new List<AuditLog>();
        var now = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            if (entry.Entity is AuditLog or ServiceCallLog or ServiceCallDailySummary)
                continue;

            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                continue;

            logs.Add(new AuditLog
            {
                EntityType = entry.Entity.GetType().Name,
                EntityId = GetEntityId(entry),
                Action = entry.State.ToString(),
                UserId = user.UserId,
                UserName = user.UserName,
                AccessBy = user.AccessBy,
                Changes = SerializeChanges(entry),
                OccurredAt = now,
                IpAddress = user.IpAddress,
                CorrelationId = user.CorrelationId,
                Source = user.Source
            });
        }

        return logs;
    }

    private static string GetEntityId(EntityEntry entry)
    {
        var key = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
        if (key?.CurrentValue is null)
            return "unknown";

        return key.CurrentValue.ToString() ?? "unknown";
    }

    private static string? SerializeChanges(EntityEntry entry)
    {
        return entry.State switch
        {
            EntityState.Added => JsonSerializer.Serialize(
                entry.Properties
                    .Where(p => !p.Metadata.IsPrimaryKey())
                    .Where(p => p.CurrentValue is not null)
                    .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue),
                JsonOptions),
            EntityState.Deleted => JsonSerializer.Serialize(
                entry.Properties
                    .Where(p => !p.Metadata.IsPrimaryKey())
                    .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue),
                JsonOptions),
            EntityState.Modified => JsonSerializer.Serialize(
                entry.Properties
                    .Where(p => p.IsModified && !p.Metadata.IsPrimaryKey())
                    .ToDictionary(
                        p => p.Metadata.Name,
                        p => new { Old = p.OriginalValue, New = p.CurrentValue }),
                JsonOptions),
            _ => null
        };
    }

    public static void ApplyAuditTimestamps(IEnumerable<EntityEntry> entries, AuditUserInfo user)
    {
        var now = DateTime.UtcNow;

        foreach (var entry in entries)
        {
            if (entry.Entity is not RequireAudit auditEntity)
                continue;

            switch (entry.State)
            {
                case EntityState.Added:
                    auditEntity.CreatedAt = now;
                    if (user.UserId.HasValue)
                        auditEntity.CreatedBy = user.UserId.Value;
                    break;
                case EntityState.Modified:
                    auditEntity.UpdatedAt = now;
                    if (user.UserId.HasValue)
                        auditEntity.UpdatedBy = user.UserId;
                    break;
                case EntityState.Deleted:
                    auditEntity.DeletedAt = now;
                    auditEntity.IsDeleted = true;
                    if (user.UserId.HasValue)
                        auditEntity.DeletedBy = user.UserId;
                    break;
            }
        }
    }
}
