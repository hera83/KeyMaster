using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class McpCatalogSnapshotConfiguration : IEntityTypeConfiguration<McpCatalogSnapshot>
{
    /// <summary>Det største katalog, KeyMaster gemmer (kanonisk JSON).</summary>
    public const int MaxCatalogLength = 1024 * 1024;

    public const int ProtocolVersionLength = 20;
    public const int ServerNameLength = 200;
    public const int ServerVersionLength = 100;

    public void Configure(EntityTypeBuilder<McpCatalogSnapshot> builder)
    {
        builder.Property(x => x.Hash).HasMaxLength(64);
        builder.Property(x => x.ProtocolVersion).HasMaxLength(ProtocolVersionLength);
        builder.Property(x => x.ServerName).HasMaxLength(ServerNameLength);
        builder.Property(x => x.ServerVersion).HasMaxLength(ServerVersionLength);
        builder.Property(x => x.CatalogJson).HasMaxLength(MaxCatalogLength);

        builder.HasIndex(x => new { x.ServiceId, x.DiscoveredAt });

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
