using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class KeyMetadataEntryConfiguration : IEntityTypeConfiguration<KeyMetadataEntry>
{
    public const int EmailLength = ConsumerConfiguration.EmailLength;
    public const int NotesLength = 2000;
    public const int OutcomeNoteLength = 1000;

    public void Configure(EntityTypeBuilder<KeyMetadataEntry> builder)
    {
        builder.Property(x => x.OwnerEmail).HasMaxLength(EmailLength);
        builder.Property(x => x.SecondaryEmail).HasMaxLength(EmailLength);
        builder.Property(x => x.Notes).HasMaxLength(NotesLength);
        builder.Property(x => x.PendingOperation).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.PendingName).HasMaxLength(RemoteKeyConfiguration.NameLength);
        builder.Property(x => x.OutcomeNote).HasMaxLength(OutcomeNoteLength);

        // Én række pr. nøgle. Rækker for oprettelser med ukendt udfald har ingen nøgle endnu (NULL er ikke unik i SQLite).
        builder.HasIndex(x => x.RemoteKeyId).IsUnique();
        builder.HasIndex(x => new { x.ServiceId, x.PendingOperation });
        builder.HasIndex(x => x.ConsumerId);

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.RemoteKey).WithOne(x => x.Metadata).HasForeignKey<KeyMetadataEntry>(x => x.RemoteKeyId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Consumer).WithMany().HasForeignKey(x => x.ConsumerId).OnDelete(DeleteBehavior.SetNull);
    }
}
