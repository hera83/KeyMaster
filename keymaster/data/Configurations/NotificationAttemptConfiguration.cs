using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class NotificationAttemptConfiguration : IEntityTypeConfiguration<NotificationAttempt>
{
    public const int MessageLength = 1000;

    public void Configure(EntityTypeBuilder<NotificationAttempt> builder)
    {
        builder.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Provider).HasMaxLength(20);
        builder.Property(x => x.ErrorCode).HasMaxLength(60);
        builder.Property(x => x.Message).HasMaxLength(MessageLength);
        builder.Property(x => x.Actor).HasMaxLength(200);

        builder.HasIndex(x => new { x.JobId, x.Number }).IsUnique();
    }
}
