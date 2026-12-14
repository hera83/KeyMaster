using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class OutboxEventConfiguration : IEntityTypeConfiguration<OutboxEvent>
{
    public const int PayloadLength = 4000;
    public const int NoteLength = 300;

    public void Configure(EntityTypeBuilder<OutboxEvent> builder)
    {
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.DedupKey).HasMaxLength(120);
        builder.Property(x => x.Payload).HasMaxLength(PayloadLength);
        builder.Property(x => x.ProcessedNote).HasMaxLength(NoteLength);

        builder.HasIndex(x => x.DedupKey).IsUnique();
        builder.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });

        builder.HasOne(x => x.Incident).WithMany().HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
    }
}
