# RemoteKeys (repository)

**Formål:** KeyMasters kopi af nøglerne på hver service, som de sidst blev set i et komplet svar fra KeyController.
**Brug det når:** opgaven skal vise, søge i eller tælle nøgler, eller skrive resultatet af en synkronisering eller af en ændring, KeyManager har sendt til servicen.
**Brug det ikke til:** at ændre nøgler på servicen (det er `IKeyControllerService` via en manager) eller rå nøgleværdier (de gemmes aldrig).
**Tabeller/filer:** `RemoteKeys` med unikt indeks på (`ServiceId`, `RemoteId`) og indeks på (`ServiceId`, `State`). Rækkerne slettes med servicen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `ApplySnapshotAsync(Guid serviceId, keys, DateTime seenAt)` | Skriver et komplet svar i én transaktion: nye nøgler tilføjes, kendte opdateres (en fjernet nøgle, der dukker op igen, bliver `Present`), og nøgler, der mangler, får `Removed` med `RemovedAt`. `LastSeenAt` sættes på alle i svaret. Returnerer antal i svaret, nye, ændrede og fjernede. Kaster `ArgumentException` ved dublerede eller tomme id'er. |
| `GetByServiceAsync(Guid serviceId)` | Alle nøgler for servicen, også fjernede, sorteret efter navn. |
| `GetCountsAsync(Guid serviceId)` | Antal til stede, aktive og fjernede. |
| `GetByIdAsync(Guid id)` | Én nøgle (KeyMasters id), eller `null`. |
| `GetByRemoteIdAsync(Guid serviceId, Guid remoteId)` | Nøglen med servicens id, eller `null`. |
| `SearchAsync(SearchRemoteKeysDto search)` | Nøgler på tværs af services med service, miljø, forbruger og status (`KeyStatus`) til listerne. Filter på tekst (navn, preview, ansvarlig), service, forbruger, status og `ExpiresBefore` (kun nøgler, der udløber senest da, sorteret efter udløb). Kun services i `search.Access`, og arkiverede services er ikke med. Status beregnes ud fra `search.Now`. `PageSize` højst `RemoteKeyRepository.MaxPageSize` (500). |
| `CountActiveByServiceAsync(serviceIds, DateTime now)` | Antal aktive nøgler pr. service med samme regel som status Aktiv i `SearchAsync`. Hver nøgle tælles én gang. Bruges af dashboardet. |
| `UpsertAsync(Guid serviceId, RemoteKeySnapshotItemDto key, DateTime seenAt)` | Skriver én nøgle fra servicens eget svar (efter Create, Update, Rollover eller en hentning før en ændring). En fjernet nøgle bliver `Present` igen, og `ExpiryRevision` tælles op, når udløbet ændres. |
| `GetNotificationTargetsAsync(SearchKeyNotificationTargetsDto search)` | Nøgler med udløb, revision, nøglens og forbrugerens e-mails og servicens navn, e-mail og synkronisering (`KeysStale`). `OnlyEligible` giver kun nøgler, der kan få påmindelser (til stede, aktive, med udløb, ikke tilbagekaldt og på en aktiv eller pauset service). Bruges af `NotificationManager`. |
| `MarkRemovedAsync(Guid id, DateTime removedAt)` | Markerer én nøgle som fjernet (efter Delete, eller når servicen svarer 404). `false`, hvis den ikke findes. |

## Faldgruber
- Status (`KeyStatus`) gemmes ikke. Den beregnes af `RemoteKeyMapper.StatusOf` ud fra `State`, `IsActive`, `ExpiresAt` og KeyMasters oplysninger (`KeyMetadataEntries`: ventende handling og `RevokedAt`). Tilbagekaldt vinder over Fjernet, og Ukendt udfald vinder over resten.
- Kald kun `ApplySnapshotAsync` med et vellykket, komplet svar. Et ufuldstændigt svar ville markere alle nøgler som fjernet.
- Intet slettes. `Removed` betyder, at servicen ikke længere har nøglen.
- `ExpiryRevision` tælles op, hver gang `ExpiresAt` ændres på servicen, og starter på 0 for en ny nøgle. Udløbsadviseringen (step 14) bruger den til ikke at sende samme advarsel to gange.
- `KeyPreview` er servicens preview (fx `ak_1a2b3c4d5e…`). Den rå nøgle findes kun i svaret fra Create og Rollover og gemmes aldrig.
