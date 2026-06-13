using Microsoft.EntityFrameworkCore;
using Zurvan.Context;
using Zurvan.Entities;

namespace Zurvan.Repository.Admin;

public class SubscriptionAdminRepository(EsbDbContext db)
{
    public Task<List<SubscriptionSchema>> GetSchemasAsync() =>
        db.SubscriptionSchemas.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    public Task<SubscriptionSchema?> GetSchemaByIdAsync(int id) =>
        db.SubscriptionSchemas.FindAsync(id).AsTask();

    public async Task<SubscriptionSchema> CreateSchemaAsync(SubscriptionSchema schema)
    {
        db.SubscriptionSchemas.Add(schema);
        await db.SaveChangesAsync();
        return schema;
    }

    public async Task UpdateSchemaAsync(SubscriptionSchema schema)
    {
        db.SubscriptionSchemas.Update(schema);
        await db.SaveChangesAsync();
    }

    public async Task DeleteSchemaAsync(int id)
    {
        var schema = await db.SubscriptionSchemas.FindAsync(id);
        if (schema is null) return;
        db.SubscriptionSchemas.Remove(schema);
        await db.SaveChangesAsync();
    }

    public Task<List<UserSubscription>> GetUserSubscriptionsAsync() =>
        db.UserSubscriptions
            .AsNoTracking()
            .Include(us => us.Service)
            .Include(us => us.SubscriptionSchema)
            .Include(us => us.User)
            .OrderByDescending(us => us.Id)
            .ToListAsync();

    public Task<UserSubscription?> GetUserSubscriptionByIdAsync(int id) =>
        db.UserSubscriptions
            .Include(us => us.Service)
            .Include(us => us.SubscriptionSchema)
            .Include(us => us.User)
            .FirstOrDefaultAsync(us => us.Id == id);

    public async Task<UserSubscription> CreateUserSubscriptionAsync(UserSubscription subscription)
    {
        db.UserSubscriptions.Add(subscription);
        await db.SaveChangesAsync();
        return subscription;
    }

    public async Task UpdateUserSubscriptionAsync(UserSubscription subscription)
    {
        db.UserSubscriptions.Update(subscription);
        await db.SaveChangesAsync();
    }

    public async Task DeleteUserSubscriptionAsync(int id)
    {
        var subscription = await db.UserSubscriptions.FindAsync(id);
        if (subscription is null) return;
        db.UserSubscriptions.Remove(subscription);
        await db.SaveChangesAsync();
    }
}
