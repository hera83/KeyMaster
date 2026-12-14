using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class IncidentEventConfiguration : IEntityTypeConfiguration<IncidentEvent>
{
    public const int TextLength = 2000;

    public void Configure(EntityTypeBuilder<IncidentEvent> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Text).HasMaxLength(TextLength);
        builder.Property(x => x.Actor).HasMaxLength(IncidentConfiguration.ActorLength);

        builder.HasIndex(x => new { x.IncidentId, x.At });
    }
}
