namespace keymaster.Infrastructure.Authentication;

public static class UserClaimTypes
{
    public const string DisplayName = "display_name";
    public const string SecurityStamp = "security_stamp";

    /// <summary>Hvordan brugeren loggede ind: <see cref="PasswordMethod"/> eller <see cref="MfaMethod"/> (navnet fra OpenID Connect).</summary>
    public const string AuthenticationMethod = "amr";

    /// <summary>Hvornår brugeren sidst loggede ind eller bekræftede sin identitet, i unix-sekunder (UTC).</summary>
    public const string AuthenticatedAt = "auth_time";

    public const string PasswordMethod = "pwd";
    public const string MfaMethod = "mfa";
}
