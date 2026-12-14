using keymaster.Repositories.Users.Dtos;

namespace keymaster.Repositories.Users.Interfaces;

public interface IUserRepository
{
    Task<bool> AnyAsync(CancellationToken cancellationToken = default);

    Task<List<UserDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<UserDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Aktiv bruger med korrekt adgangskode, ellers null. Opgraderer hashet, hvis det er nødvendigt. Sætter ikke LastLoginAt (se RecordLoginAsync).</summary>
    Task<UserDto?> ValidateCredentialsAsync(string userName, string password, CancellationToken cancellationToken = default);

    /// <summary>Er adgangskoden rigtig for en aktiv bruger? Bruges til genbekræftelse.</summary>
    Task<bool> VerifyPasswordAsync(Guid id, string password, CancellationToken cancellationToken = default);

    /// <summary>Sætter LastLoginAt, når login er helt færdigt (efter en evt. kode).</summary>
    Task<bool> RecordLoginAsync(Guid id, DateTime loginAt, CancellationToken cancellationToken = default);

    Task<UserDto?> CreateAsync(CreateUserDto dto, CancellationToken cancellationToken = default);

    Task<UserDto?> UpdateAsync(Guid id, UpdateUserDto dto, CancellationToken cancellationToken = default);

    Task<bool> SetPasswordAsync(Guid id, string newPassword, CancellationToken cancellationToken = default);

    Task<UserDto?> ChangePasswordAsync(Guid id, string currentPassword, string newPassword, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Brugerens totrinsbekræftelse (id'er på hemmeligheder og antal ubrugte gendannelseskoder), eller null.</summary>
    Task<UserTwoFactorDto?> GetTwoFactorAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sætter (eller fjerner) hemmeligheden under tilmelding. False, hvis brugeren ikke findes.</summary>
    Task<bool> SetPendingTotpSecretAsync(Guid id, Guid? secretId, CancellationToken cancellationToken = default);

    /// <summary>Slår totrinsbekræftelse til, erstatter gendannelseskoderne og skifter SecurityStamp. Null, hvis brugeren ikke findes.</summary>
    Task<UserDto?> EnableTwoFactorAsync(Guid id, EnableTwoFactorDto dto, CancellationToken cancellationToken = default);

    /// <summary>Slår totrinsbekræftelse fra, sletter gendannelseskoderne og skifter SecurityStamp. Hemmelighederne slettes af kalderen. Null, hvis brugeren ikke findes.</summary>
    Task<UserDto?> DisableTwoFactorAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Erstatter gendannelseskoderne. False, hvis brugeren ikke findes eller ikke har totrinsbekræftelse.</summary>
    Task<bool> ReplaceRecoveryCodesAsync(Guid id, IReadOnlyCollection<string> codeHashes, CancellationToken cancellationToken = default);

    /// <summary>Bruger et TOTP-tidsvindue atomisk. False, hvis vinduet (eller et nyere) allerede er brugt.</summary>
    Task<bool> TryUseTotpTimeStepAsync(Guid id, long timeStep, CancellationToken cancellationToken = default);

    /// <summary>Bruger en gendannelseskode atomisk. False, hvis koden ikke findes eller er brugt.</summary>
    Task<bool> TryUseRecoveryCodeAsync(Guid id, string codeHash, DateTime usedAt, CancellationToken cancellationToken = default);
}
