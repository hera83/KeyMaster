# Services (manager)

**Formål:** service-registeret med dets nøgler: registrering, ret, nøgleskift, arkivering, gendannelse, pause og genoptag samt adgang pr. bruger. Manageren er det eneste sted, der gemmer en services Master Key og overvågningsnøgle i secret store.
**Brug det når:** en controller (eller senere et baggrundsjob) arbejder med services. `ServicesController` og `UsersController.Access` bruger den.
**Brug det ikke til:** at kalde servicen (det er KeyController-adapteren fra step 08) eller at læse en nøgle i klartekst (det er `ISecretRepository.RevealAsync` lige før kaldet).
**Bruger:** `IServiceRepository`, `IUserServiceScopeRepository` og `ISecretRepository` (formålene `service.master-key` og `service.monitor-key`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchServicesDto search)` / `GetFilterOptionsAsync(ServiceAccessDto access)` / `GetByIdAsync(Guid id)` / `GetSummariesAsync()` | Videre til `IServiceRepository`. |
| `RegisterAsync(SaveServiceDto service, string masterKey, string? monitorKey)` | Gemmer nøglerne krypteret, opretter servicen som Kladde med deres id'er og sletter nøglerne igen, hvis servicen afvises (dublet). |
| `UpdateAsync(Guid id, SaveServiceDto service, Guid expectedStamp)` | Videre til repositoriet (felter og grænseflader, ikke nøgler). |
| `ReplaceMasterKeyAsync(Guid id, string masterKey)` | Ny værdi i den eksisterende hemmelighed (samme id) og nyt `RotatedAt`. `NotFound`, `InvalidStatus` (arkiveret) eller `Replaced`. |
| `SetMonitorKeyAsync(Guid id, string monitorKey)` | Tilføjer (`Added`) eller erstatter (`Replaced`) overvågningsnøglen. |
| `RemoveMonitorKeyAsync(Guid id)` | Fjerner nøglerækken og sletter hemmeligheden. `NotSet`, hvis der ingen er. |
| `ArchiveAsync` / `RestoreAsync` / `PauseAsync` / `ResumeAsync` | Videre til repositoriet. |
| `GetUserAccessAsync(Guid userId)` / `SetUserAccessAsync(Guid userId, UserServiceAccessDto access)` | Brugerens adgang til miljøer og services via `IUserServiceScopeRepository`. |

## Faldgruber
- Nøglerne findes kun som parametre og i secret store. De må aldrig komme i en Dto, ViewModel, log, revisionslog eller exception.
- Et nøgleskift genbruger hemmelighedens id, så servicens nøglerække ikke ændres. Værdien overskrives, og den gamle kan ikke findes igen.
- En arkiveret service kan ikke få skiftet nøgler. Gendan den først.
- `SetUserAccessAsync` tjekker ikke rollen. Controlleren afviser ændringer for administratorer, som altid har adgang til alt.
