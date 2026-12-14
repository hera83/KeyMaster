namespace keymaster.Managers.TwoFactor.Dtos;

/// <summary>Udfaldet af en handling med totrinsbekræftelse. Controlleren oversætter det til en besked.</summary>
public enum TwoFactorResult
{
    Success,

    /// <summary>Koden er forkert, har forkert format eller er for gammel.</summary>
    InvalidCode,

    /// <summary>Koden var rigtig, men dens tidsvindue (eller en nyere kode) er allerede brugt.</summary>
    CodeAlreadyUsed,

    /// <summary>Adgangskoden er forkert (genbekræftelse).</summary>
    InvalidPassword,

    /// <summary>Brugeren har ikke en tilmelding i gang (eller har allerede totrinsbekræftelse).</summary>
    NotEnrolling,

    /// <summary>Brugeren findes ikke, er deaktiveret, har fået ny security stamp eller har ikke totrinsbekræftelse.</summary>
    NotAvailable
}
