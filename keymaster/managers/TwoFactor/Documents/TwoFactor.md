# TwoFactor (manager)

**Formål:** totrinsbekræftelse (TOTP efter RFC 6238) for brugerne: tilmelding, login med kode eller gendannelseskode, genbekræftelse, nye gendannelseskoder, frakobling og nulstilling.
**Brug det når:** opgaven handler om brugerens anden faktor, eller når en bruger slettes (hemmelighederne i secret store skal med).
**Brug det ikke til:** adgangskoder og almindelig brugeradministration (det er `IUserRepository`).
**Bruger:** `IUserRepository` (brugeren, `LastTotpTimeStep` og gendannelseskoderne i `UserRecoveryCodes`), `ISecretRepository` (TOTP-hemmeligheden med formålet `user.totp`) og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetUserForLoginAsync(Guid userId, Guid securityStamp)` | Brugeren i login-mellemtrinnet, hvis den er aktiv og har samme stamp. Ellers `null`. |
| `GetStatusAsync(Guid userId)` | Slået til, hvornår, og antal ubrugte gendannelseskoder. `null`, hvis brugeren ikke findes. |
| `StartEnrollmentAsync(Guid userId)` | Nøgle (base32) og `otpauth://`-adresse til QR-koden. Genbruger den ventende hemmelighed. `null`, hvis brugeren ikke findes, er deaktiveret eller allerede er tilmeldt. |
| `ConfirmEnrollmentAsync(Guid userId, string code, Guid? loginStamp)` | Bekræfter med en kode, slår totrin til, laver 10 gendannelseskoder og skifter stamp. Med `loginStamp` er det en del af login og sætter `LastLoginAt`. |
| `VerifyLoginCodeAsync(Guid userId, Guid securityStamp, string code)` | Login med en kode fra appen. Afviser en kode, hvis tidsvindue (eller et nyere) er brugt. Sætter `LastLoginAt`. |
| `RedeemRecoveryCodeAsync(Guid userId, Guid securityStamp, string code)` | Login med en gendannelseskode. Koden kan kun bruges én gang. Sætter `LastLoginAt`. |
| `ReauthenticateAsync(Guid userId, string password, string? code)` | Genbekræftelse: adgangskode og, hvis brugeren er tilmeldt, en kode eller en gendannelseskode. |
| `RegenerateRecoveryCodesAsync(Guid userId)` | 10 nye gendannelseskoder (de gamle virker ikke mere). `null`, hvis brugeren ikke er tilmeldt. |
| `DisableAsync(Guid userId)` | Slår totrin fra eller nulstiller: sletter hemmelighederne og koderne og skifter stamp. |
| `DeleteUserAsync(Guid userId)` | Sletter brugeren og dens hemmeligheder i secret store. |

Udfaldet står i `TwoFactorOutcomeDto.Result` (`TwoFactorResult`): `Success`, `InvalidCode`, `CodeAlreadyUsed`, `InvalidPassword`, `NotEnrolling` og `NotAvailable`.

## Faldgruber
- Gendannelseskoder i klartekst findes kun i `TwoFactorOutcomeDto.RecoveryCodes` og svaret fra `RegenerateRecoveryCodesAsync`. De vises én gang og må aldrig gemmes, logges eller lægges i TempData.
- `TryUseTotpTimeStepAsync` og `TryUseRecoveryCodeAsync` i repositoriet er atomiske, så to samtidige requests ikke kan bruge samme kode.
- Nøglen fra `StartEnrollmentAsync` er en hemmelighed. Den vises kun på tilmeldingssiden og aldrig efter, at tilmeldingen er bekræftet.
- Brug altid `DeleteUserAsync` og ikke `IUserRepository.DeleteAsync`, ellers bliver hemmelighederne liggende i `Secrets`.
