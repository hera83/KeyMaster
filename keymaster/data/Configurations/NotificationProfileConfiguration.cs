using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class NotificationProfileConfiguration : IEntityTypeConfiguration<NotificationProfile>
{
    public const int ReminderDaysLength = 100;
    public const int RecipientsLength = 1000;

    public void Configure(EntityTypeBuilder<NotificationProfile> builder)
    {
        builder.Property(x => x.Scope).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.ScopeKey).HasMaxLength(60);
        builder.Property(x => x.ReminderDays).HasMaxLength(ReminderDaysLength);
        builder.Property(x => x.ExtraRecipients).HasMaxLength(RecipientsLength);
        builder.Property(x => x.OperationsRecipients).HasMaxLength(RecipientsLength);
        builder.Property(x => x.ConcurrencyStamp).IsConcurrencyToken();

        builder.HasIndex(x => x.ScopeKey).IsUnique();

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.RemoteKey).WithMany().HasForeignKey(x => x.RemoteKeyId).OnDelete(DeleteBehavior.Cascade);
    }
}
