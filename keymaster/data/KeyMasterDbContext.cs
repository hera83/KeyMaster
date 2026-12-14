using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Data;

public class KeyMasterDbContext(DbContextOptions<KeyMasterDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<UserRecoveryCode> UserRecoveryCodes => Set<UserRecoveryCode>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<Secret> Secrets => Set<Secret>();
    public DbSet<AllowedDestination> AllowedDestinations => Set<AllowedDestination>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceEndpoint> ServiceEndpoints => Set<ServiceEndpoint>();
    public DbSet<ServiceCredential> ServiceCredentials => Set<ServiceCredential>();
    public DbSet<UserServiceScope> UserServiceScopes => Set<UserServiceScope>();
    public DbSet<RemoteKey> RemoteKeys => Set<RemoteKey>();
    public DbSet<SyncRun> SyncRuns => Set<SyncRun>();
    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<Consumer> Consumers => Set<Consumer>();
    public DbSet<KeyMetadataEntry> KeyMetadataEntries => Set<KeyMetadataEntry>();
    public DbSet<MonitorCheck> MonitorChecks => Set<MonitorCheck>();
    public DbSet<MonitorResult> MonitorResults => Set<MonitorResult>();
    public DbSet<MonitorAggregate> MonitorAggregates => Set<MonitorAggregate>();
    public DbSet<WorkerHeartbeat> WorkerHeartbeats => Set<WorkerHeartbeat>();
    public DbSet<McpCatalogSnapshot> McpCatalogSnapshots => Set<McpCatalogSnapshot>();
    public DbSet<McpCatalogChange> McpCatalogChanges => Set<McpCatalogChange>();
    public DbSet<McpToolTest> McpToolTests => Set<McpToolTest>();
    public DbSet<AlarmRule> AlarmRules => Set<AlarmRule>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentEndpoint> IncidentEndpoints => Set<IncidentEndpoint>();
    public DbSet<IncidentEvent> IncidentEvents => Set<IncidentEvent>();
    public DbSet<MaintenanceWindow> MaintenanceWindows => Set<MaintenanceWindow>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<SmtpConfiguration> SmtpConfigurations => Set<SmtpConfiguration>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<NotificationJob> NotificationJobs => Set<NotificationJob>();
    public DbSet<NotificationAttempt> NotificationAttempts => Set<NotificationAttempt>();
    public DbSet<NotificationProfile> NotificationProfiles => Set<NotificationProfile>();
    public DbSet<ApiDocument> ApiDocuments => Set<ApiDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KeyMasterDbContext).Assembly);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        // Revisionsloggen kan kun tilføjes til. Den eneste sletning er oprydning efter retention (step 17).
        if (ChangeTracker.Entries<AuditEntry>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
        {
            throw new InvalidOperationException("Revisionsloggen kan kun tilføjes til. Linjer kan ikke ændres eller slettes.");
        }

        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<EntityBase>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            if (entry.State is EntityState.Added or EntityState.Modified) entry.Entity.UpdatedAt = now;
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
