using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class UserServiceScopeConfiguration : IEntityTypeConfiguration<UserServiceScope>
{
    public void Configure(EntityTypeBuilder<UserServiceScope> builder)
    {
        builder.Property(x => x.Environment).HasConversion<string>().HasMaxLength(30);
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.UserId, x.Environment }).IsUnique().HasFilter("\"Environment\" IS NOT NULL");
        builder.HasIndex(x => new { x.UserId, x.ServiceId }).IsUnique().HasFilter("\"ServiceId\" IS NOT NULL");

        // Præcis én af Environment og ServiceId.
        builder.ToTable(t => t.HasCheckConstraint("CK_UserServiceScopes_EnvironmentOrService",
            "(\"Environment\" IS NULL) <> (\"ServiceId\" IS NULL)"));
    }
}
