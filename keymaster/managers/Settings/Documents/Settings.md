# Settings (manager)

**Formål:** siderne **Administration → Generelt** og **Administration → Sikkerhed**: læser og gemmer systemindstillingerne, viser sikkerhedens tilstand og genkrypterer hemmeligheder efter et skift af krypteringsnøgle.
**Brug det når:** en administrator ser eller ændrer indstillinger, eller krypteringsnøglen roteres.
**Brug det ikke til:** at læse en indstilling i koden. Det gør `SystemSettingsProvider.Current` (singleton, uden database pr. kald).
**Bruger:** `ISystemSettingRepository`, `ISecretRepository`, `IUserRepository`, `IWorkerHeartbeatRepository`, `IAllowedDestinationRepository`, `SystemSettingsProvider`, `SecretKeyRing`, `IAuditTrail` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(SettingsPage page)` | Sidens indstillinger (Generelt eller Sikkerhed) med værdi, standard fra appsettings og et fingeraftryk (`Stamp`) til konfliktkontrol. Læser frisk fra databasen. |
| `SaveAsync(SettingsPage page, values, string stamp, Guid? actorId)` | Kontrollerer fingeraftrykket (`Conflict`, når en anden har gemt), normaliserer og validerer hver værdi (`Invalid` med fejl pr. nøgle), kontrollerer på tværs (aggregater mindst så længe som rå målinger, og kravet om totrin kan ikke slås til af en administrator uden totrin) og gemmer kun ændrede nøgler. En værdi lig med standarden gemmes ikke, så den følger appsettings. Genindlæser `SystemSettingsProvider`, så ændringen gælder med det samme, og skriver `settings.updated` med "Felt: før → efter". `Unchanged`, når intet er ændret. |
| `GetSecurityStatusAsync()` | Secret store (aktuel nøgle, tidligere nøgler og hemmeligheder pr. nøgle), brugere uden totrin, der kræver det, overvågningens hjerteslag og antal tilladte destinationer. |
| `ReencryptSecretsAsync()` | Genkrypterer hemmeligheder med en tidligere nøgle med den aktuelle (højst `MaxReencryptPerRun` = 10.000 pr. kald, i batches af 100). Skriver `secretstore.reencrypted` med antal og resultatet Failure, hvis nogle stadig mangler, eller en nøgle ikke er indlæst. |

## Faldgruber
- Indstillingerne indeholder aldrig hemmeligheder. Krypteringsnøglen, SMTP-adgangskoden og koden til nødnulstilling står kun i konfigurationen eller secret store.
- `SystemSettingsProvider` genindlæser også i baggrunden efter 30 sekunder, så flere instanser får ændringen uden genstart. Den instans, der gemmer, får den med det samme.
- Sessionens længde gælder nye logins og cookies, der fornyes. Eksisterende cookies beholder deres udløb, til de fornyes.
- Genkrypteringen ændrer ikke værdierne, kun nøglen. Den kan afbrydes og køres igen, fordi hver række kun opdateres, hvis den stadig har den gamle ciphertext.
