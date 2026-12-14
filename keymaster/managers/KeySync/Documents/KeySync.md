# KeySync (manager)

**Formål:** test af Master Key, aktivering af en kladde og synkronisering af servicens nøgler fra KeyController til KeyMasters kopi (`RemoteKeys`).
**Bruger:** `IServiceRepository`, `IRemoteKeyRepository`, `ISyncRunRepository`, `ILeaseRepository`, `ISecretRepository` (Master Key lige før kaldet), `IKeyControllerService`, `IAuditTrail` og `TimeProvider`.
**Kaldes af:** `ServicesController` (`KeyController`, `TestMasterKey` og `Sync`) og `KeySyncWorker`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `TestMasterKeyAsync(Guid serviceId)` | `ValidateAsync` mod KeyController. Resultatet gemmes på servicen og i revisionsloggen (`service.master_key_tested`). Lykkes testen, markeres Master Key godkendt, og en kladde bliver aktiv (`service.activated`) og synkroniseres med det samme (udløser Aktivering). En aktiv service synkroniseres ikke af testen. `InvalidStatus` for en arkiveret service og `NotConfigured` uden KeyController-endpoint eller Master Key. |
| `SyncAsync(Guid serviceId, SyncTrigger trigger)` | Synkroniserer en aktiv service under leasen `keysync:{id}` (5 minutter). Et komplet svar skrives med `ApplySnapshotAsync`. Ved fejl bevares kopien, servicen markeres forældet (`KeysStale`), og intet slettes. Hver synkronisering får en række i `SyncRuns` med korrelations-id. `AlreadyRunning`, hvis leasen er taget. |
| `SyncDueAsync(TimeSpan interval, int limit)` | Synkroniserer (udløser Planlagt) de aktive services, der ikke er forsøgt inden for intervallet, ældste først. Returnerer antallet. |
| `GetOverviewAsync(Guid serviceId, int recentRuns)` | Antal nøgler i kopien og de seneste synkroniseringer til fanen KeyController. |

## Revisionslog
| Handling | Hvornår |
|---|---|
| `service.master_key_tested` | Hver test (lykkedes eller fejlede) |
| `service.activated` | En kladde blev aktiv efter en vellykket test |
| `service.keys_synced` | Hver manuel synkronisering og synkronisering ved aktivering (lykkedes eller fejlede) |
| `service.keys_sync_failed` | En planlagt synkronisering fejlede, og kopien gik fra frisk til forældet. Gentagne fejl og vellykkede planlagte synkroniseringer skrives ikke, de står i `SyncRuns`. |

## Faldgruber
- Manageren skriver selv i revisionsloggen, fordi `KeySyncWorker` ikke har en controller. Aktøren er "System" uden en indlogget bruger.
- Leasen slippes altid i `finally` med `CancellationToken.None`. Stopper processen midt i en synkronisering, udløber leasen efter 5 minutter.
- Synkroniseringen skriver kun servicens egne felter i `RemoteKeys`. Lokale felter (step 09) overskrives aldrig.
- Skift af Master Key (`ServiceManager.ReplaceMasterKeyAsync`) nulstiller `LastValidatedAt`. Fanen viser derfor, at nøglen skal testes igen.
