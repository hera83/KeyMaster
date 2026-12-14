using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class ApiDocumentConfiguration : IEntityTypeConfiguration<ApiDocument>
{
    /// <summary>Det største dokument, KeyMaster gemmer (samme som Docs-klientens største svar).</summary>
    public const int MaxContentLength = 10 * 1024 * 1024;

    public const int SourceUrlLength = 2048;
    public const int SpecVersionLength = 20;
    public const int TitleLength = 500;
    public const int DocumentVersionLength = 100;
    public const int LastErrorLength = 1000;

    public void Configure(EntityTypeBuilder<ApiDocument> builder)
    {
        builder.Property(x => x.SourceUrl).HasMaxLength(SourceUrlLength);
        builder.Property(x => x.Content).HasMaxLength(MaxContentLength);
        builder.Property(x => x.ContentHash).HasMaxLength(64);
        builder.Property(x => x.SpecVersion).HasMaxLength(SpecVersionLength);
        builder.Property(x => x.Title).HasMaxLength(TitleLength);
        builder.Property(x => x.DocumentVersion).HasMaxLength(DocumentVersionLength);
        builder.Property(x => x.LastError).HasMaxLength(LastErrorLength);

        builder.HasIndex(x => x.ServiceId).IsUnique();

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
