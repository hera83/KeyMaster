using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class SmtpConfigurationConfiguration : IEntityTypeConfiguration<SmtpConfiguration>
{
    public const int HostLength = 253;
    public const int AddressLength = 254;
    public const int NameLength = 200;

    /// <summary>Id'et på den eneste række.</summary>
    public static readonly Guid SingletonId = new("0193b9b0-0000-7000-8000-000000000001");

    public void Configure(EntityTypeBuilder<SmtpConfiguration> builder)
    {
        builder.Property(x => x.Host).HasMaxLength(HostLength);
        builder.Property(x => x.Security).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.UserName).HasMaxLength(AddressLength);
        builder.Property(x => x.SenderAddress).HasMaxLength(AddressLength);
        builder.Property(x => x.SenderName).HasMaxLength(NameLength);
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();
    }
}
