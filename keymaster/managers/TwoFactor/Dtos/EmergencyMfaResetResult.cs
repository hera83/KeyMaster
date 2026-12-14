namespace keymaster.Managers.TwoFactor.Dtos;

/// <summary>Udfaldet af en nødnulstilling af totrinsbekræftelse fra Security:EmergencyMfaReset ved opstart.</summary>
public enum EmergencyMfaResetResult
{
    /// <summary>Totrinsbekræftelsen er nulstillet, og brugeren skal tilmelde sig igen.</summary>
    Reset,

    /// <summary>Samme brugernavn og kode er brugt før. Der sker intet.</summary>
    AlreadyUsed,

    /// <summary>Brugeren findes ikke.</summary>
    UserNotFound,

    /// <summary>Brugeren er ikke en aktiv administrator.</summary>
    NotAdministrator,

    /// <summary>Brugeren har ikke totrinsbekræftelse slået til.</summary>
    NotEnabled
}
