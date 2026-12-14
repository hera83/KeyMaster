using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public const int ActorNameLength = 200;
    public const int ActionLength = 100;
    public const int TargetTypeLength = 50;
    public const int TargetIdLength = 100;
    public const int TargetNameLength = 200;
    public const int ServiceNameLength = 200;
    public const int EnvironmentLength = 50;
    public const int CorrelationIdLength = 100;
    public const int ReasonLength = 1000;
    public const int ChangesLength = 4000;

    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.Property(x => x.ActorName).HasMaxLength(ActorNameLength);
        builder.Property(x => x.Action).HasMaxLength(ActionLength);
        builder.Property(x => x.TargetType).HasMaxLength(TargetTypeLength);
        builder.Property(x => x.TargetId).HasMaxLength(TargetIdLength);
        builder.Property(x => x.TargetName).HasMaxLength(TargetNameLength);
        builder.Property(x => x.ServiceName).HasMaxLength(ServiceNameLength);
        builder.Property(x => x.Environment).HasMaxLength(EnvironmentLength);
        builder.Property(x => x.CorrelationId).HasMaxLength(CorrelationIdLength);
        builder.Property(x => x.Result).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Reason).HasMaxLength(ReasonLength);
        builder.Property(x => x.Changes).HasMaxLength(ChangesLength);

        builder.HasIndex(x => x.OccurredAt);
        builder.HasIndex(x => new { x.ServiceId, x.OccurredAt });
        builder.HasIndex(x => new { x.Action, x.OccurredAt });
        builder.HasIndex(x => new { x.ActorId, x.OccurredAt });
    }
}
