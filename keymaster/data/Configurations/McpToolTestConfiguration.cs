using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class McpToolTestConfiguration : IEntityTypeConfiguration<McpToolTest>
{
    public const int ToolNameLength = 200;
    public const int ArgumentsLength = 4000;
    public const int ExpectedTextLength = 500;
    public const int ApprovedByLength = 100;
    public const int MessageLength = 500;

    public void Configure(EntityTypeBuilder<McpToolTest> builder)
    {
        builder.Property(x => x.ToolName).HasMaxLength(ToolNameLength);
        builder.Property(x => x.ArgumentsJson).HasMaxLength(ArgumentsLength);
        builder.Property(x => x.ExpectedText).HasMaxLength(ExpectedTextLength);
        builder.Property(x => x.ApprovedBy).HasMaxLength(ApprovedByLength);
        builder.Property(x => x.LastStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LastReason).HasConversion<string>().HasMaxLength(30);
        builder.Property(x => x.LastMessage).HasMaxLength(MessageLength);

        builder.HasIndex(x => new { x.ServiceId, x.ToolName }).IsUnique();

        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
    }
}
