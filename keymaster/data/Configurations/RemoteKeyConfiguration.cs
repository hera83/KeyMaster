using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class RemoteKeyConfiguration : IEntityTypeConfiguration<RemoteKey>
{
    public const int NameLength = 200;
    public const int PreviewLength = 50;
    public const int ContactNameLength = 200;
    public const int ContactNoteLength = 1000;

    public void Configure(EntityTypeBuilder<RemoteKey> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(NameLength);
        builder.Property(x => x.KeyPreview).HasMaxLength(PreviewLength);
        builder.Property(x => x.ContactName).HasMaxLength(ContactNameLength);
        builder.Property(x => x.ContactNote).HasMaxLength(ContactNoteLength);
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(20);

        // Én række pr. nøgle pr. service.
        builder.HasIndex(x => new { x.ServiceId, x.RemoteId }).IsUnique();
        builder.HasIndex(x => new { x.ServiceId, x.State });

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
