using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public const int NameLength = 200;
    public const int GroupLength = 100;
    public const int DescriptionLength = 500;
    public const int OwnerNameLength = 200;
    public const int EmailLength = 320;
    public const int VersionLength = 50;
    public const int UrlLength = 2000;
    public const int ReasonLength = 1000;
    public const int ContractVersionLength = 50;
    public const int OutcomeLength = 50;
    public const int MessageLength = 1000;

    public void Configure(EntityTypeBuilder<Service> builder)
    {
        // NOCASE: navne sammenlignes uden forskel på store og små bogstaver.
        builder.Property(x => x.Name).HasMaxLength(NameLength).UseCollation("NOCASE");
        builder.Property(x => x.Environment).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Group).HasMaxLength(GroupLength).UseCollation("NOCASE");
        builder.Property(x => x.Description).HasMaxLength(DescriptionLength);
        builder.Property(x => x.OwnerName).HasMaxLength(OwnerNameLength);
        builder.Property(x => x.OwnerEmail).HasMaxLength(EmailLength);
        builder.Property(x => x.Version).HasMaxLength(VersionLength);
        builder.Property(x => x.ProjectType).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.BaseUrl).HasMaxLength(UrlLength);
        builder.Property(x => x.OpenApiUrl).HasMaxLength(UrlLength);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.ArchivedReason).HasMaxLength(ReasonLength);
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();
        builder.Property(x => x.ContractVersion).HasMaxLength(ContractVersionLength).HasDefaultValue("standard-v1");
        builder.Property(x => x.KeyControllerTestOutcome).HasMaxLength(OutcomeLength);
        builder.Property(x => x.KeyControllerTestMessage).HasMaxLength(MessageLength);

        // Navn + miljø er unikt blandt services, der ikke er arkiveret. Repositoriet tjekker det også og giver en pæn fejl.
        builder.HasIndex(x => new { x.Name, x.Environment }).IsUnique().HasFilter("\"Status\" <> 'Archived'");
        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => new { x.Status, x.KeysSyncAttemptedAt });

        builder.HasMany(x => x.Endpoints).WithOne(x => x.Service).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Credentials).WithOne(x => x.Service).HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
