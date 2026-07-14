using Microsoft.EntityFrameworkCore;

using Zurvan.Audit;

using Zurvan.Entities;

using Zurvan.Entities.Base;



namespace Zurvan.Context;



public class EsbDbContext(

    DbContextOptions<EsbDbContext> options,

    IAuditUserContext auditUserContext) : DbContext(options)

{

    public DbSet<User> Users { get; set; }

    public DbSet<Role> Roles { get; set; }

    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DbSet<Operation> Operations { get; set; }

    public DbSet<Header> Headers { get; set; }

    public DbSet<Entities.Service> Services { get; set; }

    public DbSet<SecurityScheme> SecuritySchemes { get; set; }

    public DbSet<ServiceSecurityScheme> ServiceSecuritySchemes { get; set; }

    public DbSet<SubscriptionSchema> SubscriptionSchemas { get; set; }

    public DbSet<Document> Documents { get; set; }

    public DbSet<Contact> Contacts { get; set; }

    public DbSet<ApiKey> ApiKeys { get; set; }

    public DbSet<UserSubscription> UserSubscriptions { get; set; }

    public DbSet<UserRole> UserRoles { get; set; }

    public DbSet<OperationParameter> OperationParameters { get; set; }

    public DbSet<OperationParameterSchema> OperationParameterSchema { get; set; }

    public DbSet<AuditLog> AuditLogs { get; set; }

    public DbSet<ServiceCallLog> ServiceCallLogs { get; set; }

    public DbSet<ServiceCallDailySummary> ServiceCallDailySummaries { get; set; }



    protected override void OnModelCreating(ModelBuilder modelBuilder)

    {

        modelBuilder.Entity<AuditLog>(entity =>

        {

            entity.HasKey(e => e.Id);

            entity.Property(e => e.EntityType).HasMaxLength(128);

            entity.Property(e => e.EntityId).HasMaxLength(64);

            entity.Property(e => e.Action).HasMaxLength(16);

            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.Property(e => e.AccessBy).HasMaxLength(32);

            entity.Property(e => e.IpAddress).HasMaxLength(64);

            entity.Property(e => e.CorrelationId).HasMaxLength(64);

            entity.Property(e => e.Source).HasMaxLength(32);

            entity.HasIndex(e => e.OccurredAt);

            entity.HasIndex(e => new { e.EntityType, e.EntityId });

            entity.HasIndex(e => e.UserId);

        });



        modelBuilder.Entity<ServiceCallLog>(entity =>

        {

            entity.HasKey(e => e.Id);

            entity.Property(e => e.ServiceName).HasMaxLength(128);

            entity.Property(e => e.ServiceVersion).HasMaxLength(32);

            entity.Property(e => e.EndpointPath).HasMaxLength(512);

            entity.Property(e => e.Method).HasMaxLength(16);

            entity.Property(e => e.Path).HasMaxLength(1024);

            entity.Property(e => e.Outcome).HasMaxLength(16);

            entity.Property(e => e.AccessBy).HasMaxLength(32);

            entity.Property(e => e.CorrelationId).HasMaxLength(64);

            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.Property(e => e.IpAddress).HasMaxLength(64);

            entity.HasIndex(e => new { e.UserId, e.OccurredAt });

            entity.HasIndex(e => new { e.UserId, e.ServiceId });

            entity.HasIndex(e => e.CorrelationId);

        });



        modelBuilder.Entity<ServiceCallDailySummary>(entity =>

        {

            entity.HasKey(e => e.Id);

            //entity.HasIndex(e => new { e.UserId, e.Date });

            //entity.HasIndex(e => new { e.UserId, e.ServiceId, e.Date })
            //    .IsUnique()
            //    .HasFilter("serviceId IS NOT NULL");

        });

    }



    public override int SaveChanges()

    {

        PrepareAudit();

        return base.SaveChanges();

    }



    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)

    {

        PrepareAudit();

        return base.SaveChangesAsync(cancellationToken);

    }



    private void PrepareAudit()

    {

        var user = auditUserContext.GetCurrent();

        var entries = ChangeTracker.Entries().ToList();



        AuditChangeTracker.ApplyAuditTimestamps(entries, user);



        var auditEntries = AuditChangeTracker.CreateEntries(entries, user);

        if (auditEntries.Count > 0)

            AuditLogs.AddRange(auditEntries);

    }

}


