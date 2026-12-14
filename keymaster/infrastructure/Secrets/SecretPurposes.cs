namespace keymaster.Infrastructure.Secrets;

/// <summary>Formålene (Secret.Purpose) for hemmeligheder i secret store. Et nyt formål tilføjes i det step, der bruger det.</summary>
public static class SecretPurposes
{
    /// <summary>En brugers TOTP-hemmelighed til totrinsbekræftelse (base32).</summary>
    public const string UserTotp = "user.totp";
}
