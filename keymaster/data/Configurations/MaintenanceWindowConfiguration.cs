using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class MaintenanceWindowConfiguration : IEntityTypeConfiguration<MaintenanceWindow>
{
    public const int ReasonLength = 500;

    public void Configure(EntityTypeBuilder<MaintenanceWindow> builder)
    {
        builder.Property(x => x.Scope).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Environment).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Reason).HasMaxLength(ReasonLength);
        builder.Property(x => x.CreatedBy).HasMaxLength(IncidentConfiguration.ActorLength);
        builder.Property(x => x.EndedEarlyBy).HasMaxLength(IncidentConfiguration.ActorLength);

        builder.HasIndex(x => new { x.StartAt, x.EndAt });

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
