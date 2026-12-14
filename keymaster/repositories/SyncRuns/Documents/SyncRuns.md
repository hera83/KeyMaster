# SyncRuns (repository)

**Formål:** historikken over synkroniseringer af nøgler: hvem eller hvad der startede dem, udfaldet, antal og fejl.
**Brug det når:** opgaven skal starte eller afslutte en synkronisering eller vise de seneste.
**Brug det ikke til:** revisionsloggen (`IAuditTrail`) eller selve nøglerne (`IRemoteKeyRepository`).
**Tabeller/filer:** `SyncRuns` med indeks på (`ServiceId`, `StartedAt`). Rækkerne slettes med servicen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `StartAsync(StartSyncRunDto dto)` | Opretter rækken med udfaldet `Running`, udløser (`Scheduled`, `Manual`, `Activation`), starttid og korrelations-id. |
| `CompleteAsync(Guid id, CompleteSyncRunDto dto)` | Afslutter med `Succeeded` eller `Failed`, antal, fejlkode, fejlbesked og varighed. `false`, hvis rækken ikke findes. |
| `GetRecentAsync(Guid serviceId, int count)` | De seneste (højst 100), nyeste først. |
| `DeleteOlderThanAsync(DateTime cutoff)` | Driftshistorik (retention): sletter afsluttede synkroniseringer, der er startet før `cutoff`. Den seneste pr. service og synkroniseringer, der kører, beholdes. Returnerer antallet. |

## Faldgruber
- `ErrorMessage` redigeres med `SecretRedactor` og afkortes til 1000 tegn i mapperen. Fejlkoden er `KeyControllerOutcome`'s navn.
- En række, der står som `Running` længe, er fra en proces, der stoppede midt i en synkronisering. Leasen udløber efter 5 minutter, og næste synkronisering kører normalt.
