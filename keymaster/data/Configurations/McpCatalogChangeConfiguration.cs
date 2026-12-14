using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class McpCatalogChangeConfiguration : IEntityTypeConfiguration<McpCatalogChange>
{
    public const int ItemNameLength = 300;

    public void Configure(EntityTypeBuilder<McpCatalogChange> builder)
    {
        builder.Property(x => x.ItemKind).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ItemName).HasMaxLength(ItemNameLength);
        builder.Property(x => x.ChangeKind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Severity).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(x => new { x.ServiceId, x.DetectedAt });

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
        // Ændringerne bevares, når gamle kataloger ryddes op (kun de seneste kataloger pr. service gemmes).
        builder.HasOne(x => x.Snapshot).WithMany().HasForeignKey(x => x.SnapshotId).OnDelete(DeleteBehavior.SetNull);
    }
}
