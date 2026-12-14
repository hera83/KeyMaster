namespace keymaster.Repositories.Users.Dtos;

/// <summary>Brugerens totrinsbekræftelse: id'erne på hemmelighederne i secret store og antallet af ubrugte gendannelseskoder.</summary>
public class UserTwoFactorDto
{
    public Guid UserId { get; set; }

    /// <summary>Den bekræftede TOTP-hemmelighed. Null, når totrinsbekræftelse ikke er slået til.</summary>
    public Guid? TotpSecretId { get; set; }

    /// <summary>Hemmeligheden under tilmelding, før den er bekræftet med en kode.</summary>
    public Guid? PendingTotpSecretId { get; set; }

    public DateTime? TwoFactorEnabledAt { get; set; }

    public int RemainingRecoveryCodes { get; set; }
}
