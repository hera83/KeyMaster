using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class NotificationJobConfiguration : IEntityTypeConfiguration<NotificationJob>
{
    public const int RecipientLength = 254;
    public const int SubjectLength = 300;
    public const int BodyLength = 64000;
    public const int ErrorLength = 1000;

    public void Configure(EntityTypeBuilder<NotificationJob> builder)
    {
        builder.Property(x => x.Source).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.TemplateType).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Recipient).HasMaxLength(RecipientLength);
        builder.Property(x => x.Subject).HasMaxLength(SubjectLength);
        builder.Property(x => x.TextBody).HasMaxLength(BodyLength);
        builder.Property(x => x.HtmlBody).HasMaxLength(BodyLength);
        builder.Property(x => x.DedupKey).HasMaxLength(200);
        builder.Property(x => x.State).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LeaseOwner).HasMaxLength(200);
        builder.Property(x => x.ErrorCode).HasMaxLength(60);
        builder.Property(x => x.LastError).HasMaxLength(ErrorLength);
        builder.Property(x => x.MessageId).HasMaxLength(300);

        builder.HasIndex(x => x.DedupKey).IsUnique();
        builder.HasIndex(x => new { x.State, x.NextAttemptAt });
        builder.HasIndex(x => x.CreatedAt);

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasMany(x => x.AttemptLog).WithOne(x => x.Job).HasForeignKey(x => x.JobId).OnDelete(DeleteBehavior.Cascade);
    }
}
