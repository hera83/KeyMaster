using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class LeaseConfiguration : IEntityTypeConfiguration<Lease>
{
    public const int NameLength = 200;
    public const int OwnerLength = 100;

    public void Configure(EntityTypeBuilder<Lease> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(NameLength);
        builder.Property(x => x.Owner).HasMaxLength(OwnerLength);
        builder.HasIndex(x => x.Name).IsUnique();
    }
}
