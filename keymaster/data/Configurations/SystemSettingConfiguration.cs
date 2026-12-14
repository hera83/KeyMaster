using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public const int KeyLength = 100;
    public const int ValueLength = 2000;

    public void Configure(EntityTypeBuilder<SystemSetting> builder)
    {
        builder.Property(x => x.Key).HasMaxLength(KeyLength);
        builder.Property(x => x.Value).HasMaxLength(ValueLength);
        builder.HasIndex(x => x.Key).IsUnique();
    }
}
