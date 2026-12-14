namespace keymaster.ViewModels.Shared;

/// <summary>Det, brugeren skal bruge for at tilføje KeyMaster i sin authenticator-app. Vises kun under tilmeldingen.</summary>
public class TotpSetupViewModel
{
    /// <summary>Nøglen i grupper på fire tegn til manuel indtastning.</summary>
    public string SharedKey { get; set; } = string.Empty;

    /// <summary>QR-koden som færdig SVG fra QrCodeHelper.</summary>
    public string QrCodeSvg { get; set; } = string.Empty;
}
