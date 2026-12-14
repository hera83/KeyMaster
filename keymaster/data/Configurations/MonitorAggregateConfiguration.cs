using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class MonitorAggregateConfiguration : IEntityTypeConfiguration<MonitorAggregate>
{
    public void Configure(EntityTypeBuilder<MonitorAggregate> builder)
    {
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.Period).HasConversion<string>().HasMaxLength(10);

        builder.HasIndex(x => new { x.CheckId, x.Period, x.PeriodStart }).IsUnique();
        builder.HasIndex(x => new { x.Period, x.PeriodStart });

        builder.HasOne(x => x.Check).WithMany().HasForeignKey(x => x.CheckId).OnDelete(DeleteBehavior.Cascade);
    }
}
