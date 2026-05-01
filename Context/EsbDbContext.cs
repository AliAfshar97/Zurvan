using EsbOne.Entities;
using EsbOne.Entities.Base;

using Microsoft.EntityFrameworkCore;

public class EsbDbContext : DbContext
{
    public EsbDbContext(DbContextOptions<EsbDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Role> Roles { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
    public DbSet<ServiceEndpoint> ServiceEndpoints { get; set; }
    public DbSet<Header> Headers { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<SecurityScheme> SecuritySchemes { get; set; }
    public DbSet<ServiceSecurityScheme> ServiceSecuritySchemes { get; set; }
    public DbSet<SubscriptionSchema> SubscriptionSchemas { get; set; }
    //public DbSet<Subscription> Subscriptions { get; set; }
    public DbSet<Document> Documents { get; set; }
    public DbSet<Contact> Contacts { get; set; }
    public DbSet<ApiKey> ApiKeys { get; set; }
    public DbSet<UserSubscription> UserSubscriptions { get; set; }
    public DbSet<UserRole> UserRoles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        //modelBuilder.Entity<Subscription>()
        //    .HasIndex(s => new { s.UserId, s.ServiceId })
        //    .IsUnique();
    }

    public override int SaveChanges()
    {
        var entries = ChangeTracker.Entries<RequireAudit>();

        foreach (var entry in entries)
        {
            var now = DateTime.UtcNow;

            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }

        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var entries = ChangeTracker.Entries<RequireAudit>();
        foreach (var entry in entries)
        {
            var now = DateTime.UtcNow;
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
            }
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
        return base.SaveChangesAsync(cancellationToken);
    }
}