# RemoteKeys (repository)

**Formål:** KeyMasters kopi af nøglerne på hver service, som de sidst blev set i et komplet svar fra KeyController.
**Brug det når:** opgaven skal vise eller tælle en services nøgler, eller skrive resultatet af en synkronisering.
**Brug det ikke til:** at ændre nøgler på servicen (det er `IKeyControllerService` via en manager) eller rå nøgleværdier (de gemmes aldrig).
**Tabeller/filer:** `RemoteKeys` med unikt indeks på (`ServiceId`, `RemoteId`) og indeks på (`ServiceId`, `State`). Rækkerne slettes med servicen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ApplySnapshotAsync(Guid serviceId, keys, DateTime seenAt)` | Skriver et komplet svar i én transaktion: nye nøgler tilføjes, kendte opdateres (en fjernet nøgle, der dukker op igen, bliver `Present`), og nøgler, der mangler, får `Removed` med `RemovedAt`. `LastSeenAt` sættes på alle i svaret. Returnerer antal i svaret, nye, ændrede og fjernede. Kaster `ArgumentException` ved dublerede eller tomme id'er. |
| `GetByServiceAsync(Guid serviceId)` | Alle nøgler for servicen, også fjernede, sorteret efter navn. |
| `GetCountsAsync(Guid serviceId)` | Antal til stede, aktive og fjernede. |

## Faldgruber
- Kald kun `ApplySnapshotAsync` med et vellykket, komplet svar. Et ufuldstændigt svar ville markere alle nøgler som fjernet.
- Intet slettes. `Removed` betyder, at servicen ikke længere har nøglen.
- `ExpiryRevision` tælles op, hver gang `ExpiresAt` ændres på servicen, og starter på 0 for en ny nøgle. Udløbsadviseringen (step 14) bruger den til ikke at sende samme advarsel to gange.
- `KeyPreview` er servicens preview (fx `ak_1a2b3c4d5e…`). Den rå nøgle findes kun i svaret fra Create og Rollover og gemmes aldrig.
