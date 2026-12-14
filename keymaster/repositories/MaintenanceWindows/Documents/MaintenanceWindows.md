# MaintenanceWindows (repository)

**Formål:** vedligeholdelsesvinduer, hvor notifikationer om hændelser undertrykkes, mens målingerne fortsætter.
**Brug det når:** opgaven skal planlægge, vise eller afslutte vedligeholdelse, eller finde de vinduer, der er aktive nu.
**Brug det ikke til:** at slå overvågningen fra (det er Pause på servicen).
**Tabeller/filer:** `MaintenanceWindows` (scope, start og slut i UTC, årsag, hvem der planlagde og hvem der afsluttede før tid).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetActiveAsync(DateTime now)` | Vinduer, hvor `StartAt <= now < EndAt`. Bruges af alarmernes evaluering. |
| `GetRecentAsync(DateTime endedSince)` | Aktive, planlagte og dem, der sluttede efter `endedSince`, med servicens navn og miljø. |
| `GetByIdAsync(Guid id)` | Ét vindue, eller `null`. |
| `CreateAsync(CreateMaintenanceWindowDto dto)` | Gemmer et vindue. Årsagen redigeres med `SecretRedactor` og afkortes i mapperen. |
| `EndAsync(Guid id, DateTime now, string endedBy)` | Afslutter et aktivt vindue nu, eller aflyser et planlagt (slut sættes til start). Atomisk med `ExecuteUpdate`. `false`, når vinduet allerede er slut eller aflyst. |

## Faldgruber
- `MaintenanceWindowDto.Covers(serviceId, miljø)` afgør, om et vindue dækker en service. KeyMasters egne hændelser (fx Overvågningen kører ikke) dækkes kun af vinduer for alle services.
- Et aflyst vindue har `EndAt == StartAt` og `EndedEarlyAt` sat.
