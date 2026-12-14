using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class MonitorCheckConfiguration : IEntityTypeConfiguration<MonitorCheck>
{
    public const int PathLength = 500;
    public const int LeaseOwnerLength = 200;
    public const int MessageLength = 500;

    public void Configure(EntityTypeBuilder<MonitorCheck> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Path).HasMaxLength(PathLength);
        builder.Property(x => x.LeaseOwner).HasMaxLength(LeaseOwnerLength);
        builder.Property(x => x.LastStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LastReason).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.LastMessage).HasMaxLength(MessageLength);

        builder.HasIndex(x => new { x.ServiceId, x.Kind }).IsUnique();
        builder.HasIndex(x => x.NextRunAt);

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
