using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class UserRecoveryCodeConfiguration : IEntityTypeConfiguration<UserRecoveryCode>
{
    public void Configure(EntityTypeBuilder<UserRecoveryCode> builder)
    {
        // SHA-256 som lowercase hex.
        builder.Property(x => x.CodeHash).HasMaxLength(64);
        builder.HasIndex(x => new { x.UserId, x.CodeHash }).IsUnique();

        // Koderne slettes sammen med brugeren.
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
