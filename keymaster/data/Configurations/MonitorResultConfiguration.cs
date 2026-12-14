using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class MonitorResultConfiguration : IEntityTypeConfiguration<MonitorResult>
{
    public const int MessageLength = 500;
    public const int ProtocolVersionLength = 20;

    public void Configure(EntityTypeBuilder<MonitorResult> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Message).HasMaxLength(MessageLength);
        builder.Property(x => x.ProtocolVersion).HasMaxLength(ProtocolVersionLength);

        builder.HasIndex(x => new { x.CheckId, x.StartedAt });
        builder.HasIndex(x => new { x.ServiceId, x.StartedAt });
        builder.HasIndex(x => x.StartedAt);

        builder.HasOne(x => x.Check).WithMany().HasForeignKey(x => x.CheckId).OnDelete(DeleteBehavior.Cascade);
    }
}
