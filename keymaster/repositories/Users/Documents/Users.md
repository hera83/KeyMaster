# Users (repository)

**Formål:** brugerne, der logger ind på KeyMaster, med hashede adgangskoder og security stamp.
**Brug det når:** opgaven handler om login, brugeradministration eller den indloggede bruger.
**Brug det ikke til:** brugere i eksterne systemer (det er en service).
**Tabeller/filer:** `Users`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AnyAsync()` | Findes der brugere? Bruges til første administrator. |
| `GetAllAsync()` | Alle brugere sorteret efter brugernavn. |
| `GetByIdAsync(Guid id)` | Én bruger, eller `null`. Bruges også af `UserCookieEvents` ved hvert request. |
| `ValidateCredentialsAsync(string userName, string password)` | Aktiv bruger med korrekt adgangskode, ellers `null`. Sætter `LastLoginAt` og opgraderer hashet, hvis `PasswordHasher` beder om det. |
| `CreateAsync(CreateUserDto dto)` | Opretter og returnerer brugeren, eller `null`, hvis brugernavnet findes. |
| `UpdateAsync(Guid id, UpdateUserDto dto)` | Opdaterer, eller `null`. Skifter `SecurityStamp`, hvis `IsAdmin` eller `IsActive` ændres. |
| `SetPasswordAsync(Guid id, string newPassword)` | Administrator sætter ny adgangskode. Skifter `SecurityStamp`. `false`, hvis brugeren ikke findes. |
| `ChangePasswordAsync(Guid id, string currentPassword, string newPassword)` | Brugerens egen ændring. `null`, hvis den nuværende adgangskode er forkert. Skifter `SecurityStamp`. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. |

## Faldgruber
- `PasswordHash` forlader aldrig repositoriet, og adgangskoder logges aldrig.
- Brugernavne sammenlignes uden forskel på store og små bogstaver (kolonnen har collation `NOCASE`).
- Ændring af adgangskode, rettigheder eller aktiv-status skifter `SecurityStamp`, så brugerens cookie afvises ved næste request. Efter brugerens egen ændring af adgangskode skal controlleren logge ind igen.
