namespace keymaster.Repositories.Users.Dtos;

/// <summary>Slår totrinsbekræftelse til med en bekræftet hemmelighed og nye gendannelseskoder.</summary>
public class EnableTwoFactorDto
{
    /// <summary>Hemmeligheden i secret store, som brugeren har bekræftet med en kode.</summary>
    public Guid TotpSecretId { get; set; }

    /// <summary>Tidsvinduet for koden, der bekræftede tilmeldingen, så den ikke kan bruges igen.</summary>
    public long ConfirmedTimeStep { get; set; }

    /// <summary>Hashene af de nye gendannelseskoder (RecoveryCodes.Hash).</summary>
    public List<string> RecoveryCodeHashes { get; set; } = [];

    public DateTime EnabledAt { get; set; }
}
