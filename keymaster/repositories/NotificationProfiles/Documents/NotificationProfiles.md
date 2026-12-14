# NotificationProfiles (repository)

**Formål:** mailreglerne for nøgler: påmindelser før udløb, mail ved udløb, fornyelse og tilbagekaldelse, modtagere og eskalering.
**Brug det når:** opgaven skal læse eller ændre, hvem der får mails om nøgler, og hvornår.
**Brug det ikke til:** alarmreglernes modtagere for hændelser (det er `AlarmRules`) eller mailkøen (det er `NotificationJobs`).
**Tabeller/filer:** `NotificationProfiles`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle regler: den globale og overskrivningerne. Planlægningen henter dem én gang pr. gennemløb. |
| `GetByScopeKeyAsync(string scopeKey)` | Reglen for `global`, `service:{id}` eller `key:{id}`, eller `null`, når scopet arver. |
| `SaveAsync(scope, scopeId, dto, expectedStamp)` | Opretter eller retter reglen for scopet. `expectedStamp` er `null`, når scopet arvede, da formularen blev vist. `NotFound`, når servicen eller nøglen ikke findes, `Concurrency` ved samtidige ændringer. |
| `DeleteAsync(string scopeKey, Guid expectedStamp)` | Sletter en service- eller nøgleregel, så scopet arver igen. Den globale regel kan ikke slettes. |

## Faldgruber
- Den globale regel (`global`) seedes af `NotificationProfileSeeder` med fast id og må aldrig slettes.
- `ReminderDays` gemmes som tekst ("30,14,7,1") og læses som en liste. Repositoriet mapper derfor i hukommelsen og ikke med en expression.
- `OperationsRecipients` (driftsteamet) gemmes kun på den globale regel.
- Rækker for en service eller en nøgle slettes sammen med servicen eller nøglen (cascade).
