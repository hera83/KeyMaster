using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class ConsumerConfiguration : IEntityTypeConfiguration<Consumer>
{
    public const int NameLength = 200;
    public const int OwnerNameLength = 200;
    public const int EmailLength = 254;
    public const int PurposeLength = 1000;
    public const int NotesLength = 2000;

    public void Configure(EntityTypeBuilder<Consumer> builder)
    {
        // NOCASE: to forbrugere må ikke hedde det samme med forskellige store og små bogstaver.
        builder.Property(x => x.Name).HasMaxLength(NameLength).UseCollation("NOCASE");
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.OwnerName).HasMaxLength(OwnerNameLength);
        builder.Property(x => x.PrimaryEmail).HasMaxLength(EmailLength);
        builder.Property(x => x.SecondaryEmail).HasMaxLength(EmailLength);
        builder.Property(x => x.Purpose).HasMaxLength(PurposeLength);
        builder.Property(x => x.Notes).HasMaxLength(NotesLength);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
