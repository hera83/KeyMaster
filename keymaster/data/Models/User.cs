namespace keymaster.Data.Models;

public class User : EntityBase
{
    public string UserName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
    public UserRole Role { get; set; } = UserRole.ReadOnly;
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }

    /// <summary>Id i secret store (Secrets) for TOTP-hemmeligheden. Null, når totrinsbekræftelse ikke er slået til.</summary>
    public Guid? TotpSecretId { get; set; }

    /// <summary>Hemmeligheden under tilmelding, før brugeren har bekræftet den med en kode.</summary>
    public Guid? PendingTotpSecretId { get; set; }

    public DateTime? TwoFactorEnabledAt { get; set; }

    /// <summary>Det seneste brugte TOTP-tidsvindue. En kode virker kun, hvis dens vindue er nyere, så den ikke kan genbruges.</summary>
    public long? LastTotpTimeStep { get; set; }
}
