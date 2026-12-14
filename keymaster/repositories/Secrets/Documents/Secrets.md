# Secrets (repository)

**Formål:** KeyMasters secret store: Master Keys, overvågningsnøgler, SMTP-adgangskoden og andre hemmeligheder, krypteret med AES-256-GCM (`SecretProtector`).
**Brug det når:** en hemmelighed skal gemmes, erstattes, slettes eller bruges i et kald til et eksternt system.
**Brug det ikke til:** almindelige indstillinger eller metadata (de hører til i deres egen tabel, som gemmer secret-id'et).
**Tabeller/filer:** `Secrets` (`Purpose`, `KeyId`, `Ciphertext`). Krypteringsnøglen står i `SecretStore:EncryptionKey`, aldrig i databasen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `CreateAsync(CreateSecretDto dto)` | Krypterer `Value` og gemmer den. Returnerer metadata (`SecretDto`) uden værdi. Den ejende tabel gemmer `Id`. |
| `GetByIdAsync(Guid id)` | Metadata, eller `null`. |
| `ReplaceAsync(Guid id, string value)` | Ny værdi med ny nonce og den aktuelle nøgle. Samme `Id` og formål. `null`, hvis den ikke findes. |
| `RevealAsync(Guid id)` | Klarteksten, eller `null`. Kun på serveren lige før et kald. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. Slet altid hemmeligheden, når det, der ejer den, slettes. |
| `GetKeyUsageAsync()` | Antal hemmeligheder pr. nøgle-id med om nøglen er den aktuelle og om den er indlæst. Til siden Sikkerhed. |
| `ReencryptAsync(int maxRows)` | Rotation: genkrypterer højst `maxRows` hemmeligheder med en tidligere nøgle (`SecretStore:PreviousEncryptionKeys`) med den aktuelle. Hver række skrives med `ExecuteUpdate` og kun, hvis ciphertexten er uændret, så en afbrudt kørsel kan fortsættes. Returnerer antal genkrypteret, ændret imens, tilbage og med en ukendt nøgle. |

## Faldgruber
- Værdien fra `RevealAsync` må aldrig logges, gemmes, lægges i en Dto, ViewModel, exception, revisionslog eller mail. Brug den i ét kald, og lad den gå ud af scope.
- `Purpose` skal være små bogstaver, tal, punktum og bindestreg (fx `service.master-key`, `smtp.password`). Formålet indgår i krypteringen, så det kan ikke ændres bagefter.
- Ciphertexten er bundet til rækkens `Id` og `Purpose`. En kopieret ciphertext i en anden række kan ikke dekrypteres.
- `ReencryptAsync` sætter `UpdatedAt` selv, fordi `ExecuteUpdate` går uden om `SaveChangesAsync`. Den rører kun rækker med en tidligere, indlæst nøgle. Rækker med en ukendt nøgle tælles og bliver stående.
- `RevealAsync` kaster `SecretStoreException`, hvis nøglen er ændret eller værdien er ødelagt. Den skal ikke fanges lokalt: brugeren skal indtaste hemmeligheden igen.
