namespace keymaster.Infrastructure.Authentication;

/// <summary>Mellemtrinnet i login: brugeren har skrevet den rigtige adgangskode, men mangler koden eller tilmeldingen.</summary>
public class TwoFactorLoginState
{
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid SecurityStamp { get; set; }

    /// <summary><see cref="TwoFactorAuthentication.VerifyStep"/> eller <see cref="TwoFactorAuthentication.EnrollStep"/>.</summary>
    public string Step { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}
