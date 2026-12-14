using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class ServiceCredentialConfiguration : IEntityTypeConfiguration<ServiceCredential>
{
    public void Configure(EntityTypeBuilder<ServiceCredential> builder)
    {
        builder.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(30);
        builder.HasIndex(x => new { x.ServiceId, x.Purpose }).IsUnique();
        builder.HasIndex(x => x.SecretId).IsUnique();
    }
}
