# KeyMetadataEntries (repository)

**Formål:** KeyMasters egne oplysninger om nøglerne på servicerne: forbruger, ejerens e-mail, sekundær e-mail, noter, om nøglen er KeyMasters systemnøgle (overvågningsnøglen), handlinger med ukendt udfald og tilbagekaldelse.
**Brug det når:** opgaven handler om de lokale felter på en nøgle eller om afstemning af ukendt udfald.
**Brug det ikke til:** servicens egne felter på nøglen (navn, preview, aktiv, ejer, formål, udløb). De ligger i `RemoteKeys`, som kun synkroniseringen og nøglehandlingerne skriver.
**Tabeller/filer:** `KeyMetadataEntries`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByRemoteKeyAsync(Guid remoteKeyId)` | Oplysningerne om nøglen, eller `null`. |
| `SaveAsync(Guid serviceId, Guid remoteKeyId, SaveKeyMetadataDto dto)` | Gemmer forbruger, e-mails og noter (opretter rækken, hvis den mangler) og nulstiller beskeden fra seneste afstemning. |
| `ClearOutcomeNoteAsync(Guid remoteKeyId)` | Fjerner beskeden fra seneste afstemning, fx efter en ny rotation. |
| `GetSystemKeyAsync(Guid serviceId)` | Servicens systemnøgle (overvågningsnøglen, som KeyMaster har oprettet), eller `null`. Der er højst én, fordi `SetSystemKeyAsync` fjerner markeringen fra de andre. |
| `SetSystemKeyAsync(Guid serviceId, Guid remoteKeyId)` | Gør nøglen til servicens systemnøgle i én transaktion. De andre nøgler på servicen mister markeringen. |
| `ClearSystemKeyAsync(Guid serviceId)` | Fjerner markeringen fra servicens nøgler. Antal ændrede. |
| `MarkRevokedAsync(Guid serviceId, Guid remoteKeyId, DateTime revokedAt)` | Markerer nøglen som tilbagekaldt. Den er ikke længere systemnøgle. |
| `AddPendingCreateAsync(Guid serviceId, string name, DateTime since, SaveKeyMetadataDto dto)` | Gemmer en oprettelse med ukendt udfald (uden nøgle) med navn, starttidspunkt og lokale felter. |
| `SetPendingRolloverAsync(Guid serviceId, Guid remoteKeyId, DateTime since)` | Gemmer en rotation med ukendt udfald. |
| `GetPendingAsync(Guid serviceId)` | Servicens ventende handlinger, ældste først. Bruges af afstemningen. |
| `GetPendingCreatesAsync(ServiceAccessDto access, Guid? serviceId)` | Ventende oprettelser til listerne, filtreret på adgang (ikke arkiverede services). |
| `LinkPendingCreateAsync(Guid id, Guid remoteKeyId, string note)` | Knytter en ventende oprettelse til den fundne nøgle (atomisk, kun hvis den stadig venter). |
| `ResolvePendingAsync(Guid id, string? note)` | Afslutter en ventende handling med en besked (atomisk). |
| `DeleteAsync(Guid id)` | Sletter rækken, fx en oprettelse, der ikke blev udført. |

## Faldgruber
- Rækken peger på kopien (`RemoteKeyId`) og ikke direkte på servicens id. Kopien slettes aldrig af synkroniseringen, så oplysningerne følger nøglen, også når den er fjernet eller tilbagekaldt.
- En nøgle kan ikke flyttes mellem services: `ServiceId` sættes kun, når rækken oprettes, og ingen metode ændrer den.
- `LinkPendingCreateAsync` og `ResolvePendingAsync` bruger `ExecuteUpdate` og sætter `UpdatedAt` selv, fordi de ikke går gennem `SaveChangesAsync`.
