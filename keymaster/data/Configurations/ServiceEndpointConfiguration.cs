using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class ServiceEndpointConfiguration : IEntityTypeConfiguration<ServiceEndpoint>
{
    public void Configure(EntityTypeBuilder<ServiceEndpoint> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Url).HasMaxLength(ServiceConfiguration.UrlLength);
        builder.Property(x => x.UrlKey).HasMaxLength(ServiceConfiguration.UrlLength);
        builder.HasIndex(x => new { x.ServiceId, x.Kind }).IsUnique();
        builder.HasIndex(x => new { x.Kind, x.UrlKey });
    }
}
