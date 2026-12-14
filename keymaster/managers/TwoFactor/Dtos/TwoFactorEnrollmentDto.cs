namespace keymaster.Managers.TwoFactor.Dtos;

/// <summary>
/// Det, brugeren skal bruge for at tilmelde sig: nøglen (base32) og adressen til QR-koden.
/// Nøglen er en hemmelighed og vises kun på tilmeldingssiden, indtil tilmeldingen er bekræftet.
/// </summary>
public class TwoFactorEnrollmentDto
{
    public string SharedKey { get; set; } = string.Empty;
    public string AuthenticatorUri { get; set; } = string.Empty;
}
