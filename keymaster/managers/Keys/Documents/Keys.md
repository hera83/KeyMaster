# Keys (manager)

**Formål:** fælles API-nøgler på services (oprettelse, rettelse, fornyelse, deaktivering, rotation, tilbagekald og KeyMasters overvågningsnøgle) og forbrugere.
**Bruger:** `IServiceRepository`, `IRemoteKeyRepository`, `IKeyMetadataEntryRepository`, `IConsumerRepository`, `ILeaseRepository`, `ISecretRepository` (Master Key lige før kaldet og overvågningsnøglen), `IKeyControllerService`, `IOutboxEventRepository` (nøglehændelser til mails), `IAuditTrail`, `DisplayTimeZone` og `TimeProvider`.
**Kaldes af:** `ApiKeysController` og `ConsumersController`. `ServicesController` og `MonitoringController` læser overvågningsnøglen (`GetMonitorKeyAsync`).

## Sådan virker en ændring
1. Kalderen har kontrolleret rolle (`KeyManagement`, overvågningsnøglen `AdminOnly`) og adgang til servicen (`ServiceAccess`).
2. Manageren tager servicens lease (`KeySyncManager.LeaseName`, samme som synkroniseringen). Er den optaget, er udfaldet `Busy`.
3. Servicen skal være aktiv, og dens kontrakt skal være kendt og understøtte handlingen (`KeyControllerContract`). Ellers `InvalidStatus` eller `NotSupported`, og intet sendes (A10).
4. En nøgle, der er tilbagekaldt eller fjernet, giver `Removed`. En nøgle med en ventende handling giver `Pending`.
5. `expectedVersion` er `RemoteUpdatedAt.Ticks` fra den viste side. Passer den ikke med kopien, er udfaldet `Conflict`.
6. Nøglen hentes igen fra servicen (`GetKeyAsync`). 404 markerer den fjernet (`Removed`). Er den ændret på servicen, opdateres kopien, og udfaldet er `Conflict`, så intet overskrives.
7. Ændringen sendes, og kopien opdateres kun med servicens eget svar (`UpsertAsync`). Hver handling skrives i revisionsloggen med udfaldet.
8. En lykkedes fornyelse og tilbagekaldelse lægger en nøglehændelse i outboxen (`KeyRenewed` med DedupKey `key:{id}:KeyRenewed:{revision}` og `KeyRevoked` med `key:{id}:KeyRevoked`). `NotificationManager.DispatchOutboxAsync` gør den til mails efter nøglens mailregel. Payload har kun navn, udløb og revision, aldrig nøglen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchRemoteKeysDto search)` | Nøgler på tværs af services og oprettelser, der venter på afstemning, inden for brugerens adgang. |
| `GetAsync(Guid id)` | Én nøgle med service, KeyMasters oplysninger, status, kontrakt og grunden til, at den ikke kan ændres (`BlockedReason`). |
| `GetServiceAsync(Guid id)` | Servicen til fanen API-nøgler. |
| `GetFormOptionsAsync(ServiceAccessDto access)` | Services med adgang, der ikke er arkiveret, og alle forbrugere. |
| `CreateAsync(CreateKeyDto dto)` | Opretter nøglen. Udløbet skal ligge i fremtiden, og forbrugeren skal findes. Succes: den rå nøgle i `Secret` (vises én gang af kalderen og gemmes aldrig). Ukendt udfald: en ventende oprettelse, som næste synkronisering afstemmer. Den gentages aldrig (A09). |
| `UpdateAsync(Guid id, KeyFieldsDto dto, long expectedVersion)` | Retter navn, ansvarlig, formål og udløb på servicen og forbruger, e-mails og noter i KeyMaster. Ændres kun KeyMasters felter, kontaktes servicen ikke. Rører brugeren ikke datoen, bevares servicens tidspunkt. |
| `RenewAsync(Guid id, DateTime expiresAt, long expectedVersion)` | Nyt udløb (UTC, i fremtiden). |
| `SetActiveAsync(Guid id, bool active, string? reason, long expectedVersion)` | Deaktiverer eller aktiverer igen. Er nøglen allerede i den tilstand, sker intet på servicen. |
| `RotateAsync(Guid id, string reason, long expectedVersion)` | Ny værdi i `Secret`. Ukendt udfald: ventende rotation. For overvågningsnøglen gemmes værdien i secret store, og `Secret` er tom. |
| `RevokeAsync(Guid id, string reason, long expectedVersion)` | Sletter nøglen på servicen og markerer den tilbagekaldt (`RevokedAt`). Historikken bevares. For overvågningsnøglen fjernes den også fra servicen og secret store. Timeout giver `Failed` med Ukendt i revisionsloggen (Delete er idempotent og kan gentages). |
| `GetMonitorKeyAsync(Guid serviceId)` | KeyMasters overvågningsnøgle på servicen (systemnøglen) som `MonitorKeyDto` med navn, preview, status og hvornår den sidst blev skiftet, eller `null`, hvis KeyMaster ikke har oprettet en (ingen, eller sat i hånden). |
| `ChangeMonitorKeyAsync(Guid serviceId)` | Skift overvågningsnøgle med ét klik under servicens lease: er systemnøglen aktiv, roteres den (uden versionskontrol, med begrundelsen `MonitorKeyChangeReason`), og den nye værdi gemmes i secret store. Er den deaktiveret, udløbet, fjernet eller sat i hånden, eller svarer rotationen 404, oprettes "KeyMaster overvågning" og markeres som systemnøgle. Beskeden fortæller, hvad der sker med den gamle. En ventende rotation eller oprettelse af overvågningsnøglen giver `Pending`, så der aldrig oprettes to. Værdien vises aldrig. |
| `SearchConsumersAsync(ServiceAccessDto access)` | Forbrugere med antal services og nøgler inden for adgangen. |
| `GetConsumerAsync`, `CreateConsumerAsync`, `UpdateConsumerAsync`, `DeleteConsumerAsync` | Forbrugere. Navnet er unikt uden forskel på store og små bogstaver. Sletning beholder nøglerne uden forbruger. |

## Udfald (`KeyActionStatus`)
`Succeeded`, `NotFound`, `InvalidStatus`, `NotSupported`, `Removed`, `Pending`, `Busy`, `NotConfigured`, `Conflict`, `Invalid`, `Failed` og `UnknownOutcome`. Kalderen viser `Message`, som aldrig indeholder nøgler.

## Revisionslog
`key.created`, `key.updated`, `key.renewed`, `key.deactivated`, `key.reactivated`, `key.rotated`, `key.revoked` og `service.monitor_key_created`. Målet er `AuditTargets.ApiKey` med servicens nøgle-id (`RemoteId`) og navnet. Ved ukendt udfald skrives resultatet Ukendt. Forbrugere skrives af `ConsumersController`.

## Faldgruber
- Den rå nøgle (`KeySecret`) må kun nå `OneTimeSecretStore` og siden `ApiKeys/Issued`. Den logges, gemmes og redirectes aldrig.
- `ConnectAsync` og `ToSnapshotItem` findes også i `KeySyncManager`. Ret begge, hvis forbindelsen eller kopien ændres.
- Påmindelser om udløb lægges ikke i kø her. Planlæggeren (`ExpirySchedulerWorker`) finder ændringen inden for 10 minutter, og mailkøen annullerer forældede påmindelser før hver afsendelse (se `managers/Notifications/Documents/Notifications.md`).
- Opret og rotér aldrig igen automatisk efter et ukendt udfald. Brugeren synkroniserer, og afstemningen afgør udfaldet.
- Rotationen (`RolloverAsync`) og oprettelsen af overvågningsnøglen (den private `CreateMonitorKeyAsync`) bruges af både `RotateAsync` og `ChangeMonitorKeyAsync`. De kaldes kun under servicens lease med en forbindelse. `ChangeMonitorKeyAsync` må ikke kalde `WithKeyAsync`, fordi leasen så ville blive taget to gange (`Busy`).
