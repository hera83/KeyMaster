using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class WorkerHeartbeatConfiguration : IEntityTypeConfiguration<WorkerHeartbeat>
{
    public const int NameLength = 50;
    public const int InstanceLength = 200;

    public void Configure(EntityTypeBuilder<WorkerHeartbeat> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(NameLength);
        builder.Property(x => x.Instance).HasMaxLength(InstanceLength);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
