# Users (repository)

**Formål:** brugerne, der logger ind på KeyMaster, med hashede adgangskoder og security stamp.
**Brug det når:** opgaven handler om login, brugeradministration eller den indloggede bruger.
**Brug det ikke til:** brugere i eksterne systemer (det er en service).
**Tabeller/filer:** `Users` og `UserRecoveryCodes` (gendannelseskoder som SHA-256-hash). TOTP-hemmeligheden ligger i secret store, og `Users` gemmer kun dens id.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AnyAsync()` | Findes der brugere? Bruges til første administrator. |
| `GetAllAsync()` | Alle brugere sorteret efter brugernavn. |
| `GetByIdAsync(Guid id)` | Én bruger, eller `null`. Bruges også af `UserCookieEvents` ved hvert request. |
| `ValidateCredentialsAsync(string userName, string password)` | Aktiv bruger med korrekt adgangskode, ellers `null`. Opgraderer hashet, hvis `PasswordHasher` beder om det. Sætter ikke `LastLoginAt`, fordi login først er færdigt efter evt. totrinsbekræftelse. |
| `VerifyPasswordAsync(Guid id, string password)` | Er adgangskoden rigtig for en aktiv bruger? Verificerer mod et dummy-hash, når brugeren ikke findes. Bruges ved genbekræftelse. |
| `RecordLoginAsync(Guid id, DateTime loginAt)` | Sætter `LastLoginAt`, når login er færdigt. |
| `CreateAsync(CreateUserDto dto)` | Opretter og returnerer brugeren, eller `null`, hvis brugernavnet findes. |
| `UpdateAsync(Guid id, UpdateUserDto dto)` | Opdaterer, eller `null`. Skifter `SecurityStamp`, hvis `Role` eller `IsActive` ændres. |
| `SetPasswordAsync(Guid id, string newPassword)` | Administrator sætter ny adgangskode. Skifter `SecurityStamp`. `false`, hvis brugeren ikke findes. |
| `ChangePasswordAsync(Guid id, string currentPassword, string newPassword)` | Brugerens egen ændring. `null`, hvis den nuværende adgangskode er forkert. Skifter `SecurityStamp`. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. Gendannelseskoderne slettes med (cascade). Brug `ITwoFactorManager.DeleteUserAsync`, så TOTP-hemmeligheden også slettes. |
| `GetTwoFactorAsync(Guid id)` | Id'erne på TOTP-hemmeligheden og den ventende hemmelighed, hvornår totrin blev slået til, og antal ubrugte gendannelseskoder. `null`, hvis brugeren ikke findes. |
| `SetPendingTotpSecretAsync(Guid id, Guid? secretId)` | Gemmer id'et på hemmeligheden under tilmelding. |
| `EnableTwoFactorAsync(Guid id, EnableTwoFactorDto dto)` | Slår totrin til i én transaktion: hemmeligheden, det brugte tidsvindue og gendannelseskoderne (erstatter de gamle). Skifter `SecurityStamp`. |
| `DisableTwoFactorAsync(Guid id)` | Slår totrin fra i én transaktion: fjerner hemmelighedens id og koderne og skifter `SecurityStamp`. Returnerer brugeren, så kalderen kan slette hemmelighederne. |
| `ReplaceRecoveryCodesAsync(Guid id, IReadOnlyCollection<string> codeHashes)` | Erstatter gendannelseskoderne. `false`, hvis brugeren ikke findes eller ikke har totrin. |
| `TryUseTotpTimeStepAsync(Guid id, long timeStep)` | Markerer et tidsvindue som brugt, atomisk (`ExecuteUpdate`). `false`, hvis vinduet eller et nyere allerede er brugt. |
| `TryUseRecoveryCodeAsync(Guid id, string codeHash, DateTime usedAt)` | Bruger en gendannelseskode, atomisk. `false`, hvis koden ikke findes eller er brugt. |

## Faldgruber
- `PasswordHash` forlader aldrig repositoriet, og adgangskoder logges aldrig.
- Brugernavne sammenlignes uden forskel på store og små bogstaver (kolonnen har collation `NOCASE`).
- Ændring af adgangskode, rettigheder, aktiv-status eller totrinsbekræftelse skifter `SecurityStamp`, så brugerens cookie afvises ved næste request. Efter brugerens egen ændring skal controlleren logge ind igen (`UserSignIn.RefreshAsync`).
- Gendannelseskoder gemmes kun som hash (`RecoveryCodes.Hash`, med brugerens id i input). De rå koder vises kun én gang af controlleren.
- `TryUseTotpTimeStepAsync` og `TryUseRecoveryCodeAsync` er det, der forhindrer, at en kode bruges to gange, også ved samtidige requests. Kald dem altid efter, at koden er kontrolleret.
