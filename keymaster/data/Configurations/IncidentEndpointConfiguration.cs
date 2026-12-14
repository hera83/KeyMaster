using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class IncidentEndpointConfiguration : IEntityTypeConfiguration<IncidentEndpoint>
{
    public const int MessageLength = 500;

    public void Configure(EntityTypeBuilder<IncidentEndpoint> builder)
    {
        builder.Property(x => x.Interface).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Reason).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Message).HasMaxLength(MessageLength);

        builder.HasIndex(x => new { x.IncidentId, x.Interface }).IsUnique();
    }
}
