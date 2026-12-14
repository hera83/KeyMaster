using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class EmailTemplateConfiguration : IEntityTypeConfiguration<EmailTemplate>
{
    public const int SubjectLength = 200;
    public const int BodyLength = 8000;

    public void Configure(EntityTypeBuilder<EmailTemplate> builder)
    {
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Subject).HasMaxLength(SubjectLength);
        builder.Property(x => x.Body).HasMaxLength(BodyLength);
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();

        builder.HasIndex(x => x.Type).IsUnique();
    }
}
