using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class AllowedDestinationConfiguration : IEntityTypeConfiguration<AllowedDestination>
{
    public const int HostLength = 300;
    public const int DescriptionLength = 500;

    public void Configure(EntityTypeBuilder<AllowedDestination> builder)
    {
        builder.Property(x => x.Host).HasMaxLength(HostLength);
        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Description).HasMaxLength(DescriptionLength);
        builder.HasIndex(x => x.Host);
    }
}
