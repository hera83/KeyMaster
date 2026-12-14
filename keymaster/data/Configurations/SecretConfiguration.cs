using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace keymaster.Data.Configurations;

public class SecretConfiguration : IEntityTypeConfiguration<Secret>
{
    public const int PurposeLength = 100;
    public const int KeyIdLength = 32;

    /// <summary>Plads til SecretProtector.MaxPlaintextBytes som base64 med nonce, tag og præfiks.</summary>
    public const int CiphertextLength = 12000;

    public void Configure(EntityTypeBuilder<Secret> builder)
    {
        builder.Property(x => x.Purpose).HasMaxLength(PurposeLength);
        builder.Property(x => x.KeyId).HasMaxLength(KeyIdLength);
        builder.Property(x => x.Ciphertext).HasMaxLength(CiphertextLength);
        builder.HasIndex(x => x.Purpose);
        builder.HasIndex(x => x.KeyId);
    }
}
