# Services (repository)

**Formål:** service-registeret: de services, KeyMaster administrerer, med deres grænseflader (KeyController, REST og MCP) og id'erne på deres nøgler i secret store.
**Brug det når:** opgaven handler om at finde, registrere, rette, arkivere, gendanne, pause eller genoptage en service, eller om hvilke nøgler en service har.
**Brug det ikke til:** selve nøgleværdierne (de ligger i `ISecretRepository`) eller adgangen pr. bruger (det er `IUserServiceScopeRepository`). Registrering og nøgleskift går gennem `IServiceManager`, som også ejer hemmelighederne.
**Tabeller/filer:** `Services`, `ServiceEndpoints` (én række pr. grænseflade, unik pr. service og slags) og `ServiceCredentials` (én række pr. formål med `SecretId`). Endpoints og nøglerækker slettes med servicen, men services slettes aldrig: de arkiveres.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchServicesDto search)` | Fritekst (navn, beskrivelse, gruppe, ansvarlig, e-mail og URL'er), miljø, gruppe, status, ansvarlig og paging (højst 200 pr. side), begrænset til `search.Access`. Arkiverede kommer kun med, når der filtreres på status Arkiveret. |
| `GetFilterOptionsAsync(ServiceAccessDto access)` | Grupper og ansvarlige til filtrene, kun fra de services, adgangen dækker. |
| `GetByIdAsync(Guid id)` | Én service med grænseflader og nøglemetadata, eller `null`. Tjekker ikke adgang: det gør `ServiceAccessHandler`. |
| `GetSummariesAsync()` | Alle services (også arkiverede) med id, navn, miljø og status, sorteret efter miljø og navn. |
| `GetManyAsync(IReadOnlyCollection<Guid> ids)` | Flere services med endpoints og nøgle-id'er, sorteret efter navn (overvågningens oversigt). |
| `GetVisibleIdsAsync(ServiceAccessDto access)` | Id'erne på de services, brugeren har adgang til, undtagen arkiverede. |
| `CreateAsync(CreateServiceDto dto)` | Opretter som Kladde med grænseflader og nøglerækker i én transaktion. `DuplicateName` eller `DuplicateKeyController`, hvis en ikke-arkiveret service i samme miljø har samme navn eller samme KeyController-URL. |
| `UpdateAsync(Guid id, SaveServiceDto dto, Guid expectedStamp)` | Retter felter og grænseflader, hvis `ConcurrencyStamp` stadig er `expectedStamp`, ellers `ConcurrencyConflict`. `InvalidStatus` for en arkiveret service. Samme dublet-kontrol som oprettelsen. |
| `ArchiveAsync(Guid id, string reason)` | Status Arkiveret med tidspunkt og begrundelse. Nøgler og historik bevares. `InvalidStatus`, hvis den allerede er arkiveret. |
| `RestoreAsync(Guid id)` | Arkiveret → Pauset (har været aktiv) eller Kladde. Dubletter kontrolleres igen, så en ny service med samme navn blokerer gendannelsen. |
| `PauseAsync(Guid id)` / `ResumeAsync(Guid id)` | Aktiv → Pauset og Pauset → Aktiv (kun med `ActivatedAt`). Ellers `InvalidStatus`. |
| `AddCredentialAsync(Guid serviceId, purpose, Guid secretId)` | Tilføjer en nøglerække. `false`, hvis servicen ikke findes eller allerede har en nøgle med formålet. |
| `RemoveCredentialAsync(Guid serviceId, purpose)` | Fjerner nøglerækken og returnerer dens `SecretId`, så kalderen kan slette hemmeligheden. `null`, hvis der ingen er. |
| `MarkCredentialRotatedAsync(Guid serviceId, purpose)` | Sætter `RotatedAt` og nulstiller `LastValidatedAt`, når værdien er skiftet. |
| `MarkCredentialValidatedAsync(Guid serviceId, purpose, DateTime validatedAt)` | Sætter `LastValidatedAt`, når servicen har godkendt nøglen. |
| `RecordKeyControllerTestAsync(Guid id, KeyControllerTestDto test)` | Gemmer seneste test af Master Key (tidspunkt, udfald, besked, status, varighed og antal nøgler). |
| `ActivateAsync(Guid id, DateTime activatedAt)` | Kladde → Aktiv med `ActivatedAt` og ny `ConcurrencyStamp`. `false` for andre statusser. |
| `RecordKeySyncAsync(Guid id, DateTime attemptedAt, bool succeeded)` | Sætter `KeysSyncAttemptedAt`. Ved succes også `KeysSyncedAt` og `KeysStale = false`, ved fejl `KeysStale = true`. Tæller `KeysSyncFailures` eller `KeysSyncSuccesses` op og nulstiller den anden (alarmen Synkronisering fejler). |
| `GetDueForKeySyncAsync(DateTime attemptedBefore, int limit)` | Id'erne på aktive services, der aldrig er forsøgt eller ikke er forsøgt siden `attemptedBefore`, ældste først. |

## Faldgruber
- Navn og gruppe sammenlignes uden forskel på store og små bogstaver (`NOCASE`). KeyController-URL'en sammenlignes på `UrlKey` (trimmet, små bogstaver og uden `/` til sidst).
- Det unikke indeks på (navn, miljø) gælder kun ikke-arkiverede services. Både dublet-tjekket og indekset afviser, så to samtidige oprettelser ikke begge lykkes (SQLite-fejl 2067 bliver til `DuplicateName`).
- `ConcurrencyStamp` skiftes ved hver ændring. En formular skal sende den stamp, den blev vist med.
- `ServiceAccessDto` uden adgang (standardværdien) giver ingen services. Administratorer får `AllServices` fra `ServiceAccess`.
- Test- og synkroniseringskolonnerne skrives med `ExecuteUpdate` uden at skifte `ConcurrencyStamp`, så en baggrundssynkronisering ikke giver en formular en konflikt. Kun aktivering skifter stemplet.
- Nye endpoints ved en rettelse (en REST- eller MCP-URL, der var tom) tilføjes med `ServiceEndpoints.AddRange` i `UpdateAsync`. De har allerede et `Id` fra `EntityBase`, så EF ellers tror, rækken findes, og laver en UPDATE, der giver `ConcurrencyConflict`. Gør det samme, hvis en ny metode lægger rækker i `Endpoints` eller `Credentials` på en indlæst service.
- Repositoriet rører aldrig hemmelighederne. Sletter du en nøglerække, så slet også hemmeligheden (det gør `ServiceManager`).
