using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class SyncRunConfiguration : IEntityTypeConfiguration<SyncRun>
{
    public const int ErrorCodeLength = 50;
    public const int ErrorMessageLength = 1000;
    public const int CorrelationIdLength = 100;

    public void Configure(EntityTypeBuilder<SyncRun> builder)
    {
        builder.Property(x => x.Trigger).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ErrorCode).HasMaxLength(ErrorCodeLength);
        builder.Property(x => x.ErrorMessage).HasMaxLength(ErrorMessageLength);
        builder.Property(x => x.CorrelationId).HasMaxLength(CorrelationIdLength);

        builder.HasIndex(x => new { x.ServiceId, x.StartedAt });

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
