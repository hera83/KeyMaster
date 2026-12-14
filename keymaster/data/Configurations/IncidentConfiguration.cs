using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public const int TitleLength = 200;
    public const int SummaryLength = 1000;
    public const int DedupKeyLength = 120;
    public const int SourceRefLength = 100;
    public const int ActorLength = 100;

    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.Property(x => x.EventType).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Priority).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Title).HasMaxLength(TitleLength);
        builder.Property(x => x.Summary).HasMaxLength(SummaryLength);
        builder.Property(x => x.DedupKey).HasMaxLength(DedupKeyLength);
        builder.Property(x => x.SourceRef).HasMaxLength(SourceRefLength);
        builder.Property(x => x.AcknowledgedBy).HasMaxLength(ActorLength);

        builder.HasIndex(x => x.Number).IsUnique();

        // Højst én aktiv hændelse pr. nøgle, også når to evalueringer kører samtidig.
        builder.HasIndex(x => x.DedupKey).IsUnique().HasFilter("\"Status\" <> 'Resolved'").HasDatabaseName("IX_Incidents_DedupKey_Active");
        builder.HasIndex(x => new { x.ServiceId, x.Status });
        builder.HasIndex(x => x.OpenedAt);

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Endpoints).WithOne(x => x.Incident).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Events).WithOne(x => x.Incident).HasForeignKey(x => x.IncidentId).OnDelete(DeleteBehavior.Cascade);
    }
}
