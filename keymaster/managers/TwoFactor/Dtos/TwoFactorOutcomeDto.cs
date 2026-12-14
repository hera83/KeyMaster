using keymaster.Repositories.Users.Dtos;

namespace keymaster.Managers.TwoFactor.Dtos;

/// <summary>Resultatet af en kode, en gendannelseskode, en tilmelding eller en genbekræftelse.</summary>
public class TwoFactorOutcomeDto
{
    public TwoFactorResult Result { get; set; }

    /// <summary>Brugeren, som den er nu (med evt. ny security stamp). Kun ved <see cref="TwoFactorResult.Success"/>.</summary>
    public UserDto? User { get; set; }

    /// <summary>Nye gendannelseskoder i klartekst (efter tilmelding). Vises én gang og gemmes aldrig.</summary>
    public List<string> RecoveryCodes { get; set; } = [];

    /// <summary>Ubrugte gendannelseskoder efter handlingen.</summary>
    public int RemainingRecoveryCodes { get; set; }

    /// <summary>Blev en gendannelseskode brugt (i stedet for en kode fra appen)?</summary>
    public bool UsedRecoveryCode { get; set; }

    public static TwoFactorOutcomeDto Failed(TwoFactorResult result) => new() { Result = result };
}
