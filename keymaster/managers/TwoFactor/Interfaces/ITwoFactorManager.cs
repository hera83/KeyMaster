using keymaster.Managers.TwoFactor.Dtos;
using keymaster.Repositories.Users.Dtos;

namespace keymaster.Managers.TwoFactor.Interfaces;

public interface ITwoFactorManager
{
    /// <summary>Brugeren i login-mellemtrinnet, hvis den er aktiv og stadig har samme security stamp. Ellers null.</summary>
    Task<UserDto?> GetUserForLoginAsync(Guid userId, Guid securityStamp, CancellationToken cancellationToken = default);

    Task<TwoFactorStatusDto?> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starter (eller fortsætter) en tilmelding: genbruger en ventende hemmelighed eller laver en ny i secret store.
    /// Null, hvis brugeren ikke findes, er deaktiveret eller allerede har totrinsbekræftelse.
    /// </summary>
    Task<TwoFactorEnrollmentDto?> StartEnrollmentAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Bekræfter tilmeldingen med en kode fra appen, slår totrinsbekræftelse til og laver 10 gendannelseskoder.
    /// Med <paramref name="loginStamp"/> er det en del af login: brugeren skal have den stamp, og LastLoginAt sættes.
    /// </summary>
    Task<TwoFactorOutcomeDto> ConfirmEnrollmentAsync(Guid userId, string code, Guid? loginStamp, CancellationToken cancellationToken = default);

    /// <summary>Login: kontrollerer en kode fra appen. En kode (og ældre koder) kan kun bruges én gang. Sætter LastLoginAt.</summary>
    Task<TwoFactorOutcomeDto> VerifyLoginCodeAsync(Guid userId, Guid securityStamp, string code, CancellationToken cancellationToken = default);

    /// <summary>Login: bruger en gendannelseskode (kun én gang). Sætter LastLoginAt.</summary>
    Task<TwoFactorOutcomeDto> RedeemRecoveryCodeAsync(Guid userId, Guid securityStamp, string code, CancellationToken cancellationToken = default);

    /// <summary>
    /// Genbekræftelse: adgangskoden og, hvis brugeren har totrinsbekræftelse, en kode fra appen eller en gendannelseskode.
    /// </summary>
    Task<TwoFactorOutcomeDto> ReauthenticateAsync(Guid userId, string password, string? code, CancellationToken cancellationToken = default);

    /// <summary>Erstatter gendannelseskoderne med 10 nye og returnerer dem i klartekst. Null, hvis brugeren ikke har totrinsbekræftelse.</summary>
    Task<List<string>?> RegenerateRecoveryCodesAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Slår totrinsbekræftelse fra (eller nulstiller den): sletter hemmelighederne og gendannelseskoderne og skifter security stamp.
    /// Null, hvis brugeren ikke findes.
    /// </summary>
    Task<UserDto?> DisableAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Nødadgang: nulstiller totrinsbekræftelsen for en aktiv administrator ud fra Security:EmergencyMfaReset (brugernavn og en
    /// engangskode), som læses ved opstart. Samme brugernavn og kode virker kun én gang (et hash gemmes i SystemSettings).
    /// Brugeren skal tilmelde sig igen. Skrives i revisionsloggen.
    /// </summary>
    Task<EmergencyMfaResetResult> EmergencyResetAsync(string userName, string code, CancellationToken cancellationToken = default);

    /// <summary>Sletter brugeren sammen med dens hemmeligheder i secret store. False, hvis brugeren ikke findes.</summary>
    Task<bool> DeleteUserAsync(Guid userId, CancellationToken cancellationToken = default);
}
