# AlarmRules (repository)

**Formål:** alarmreglerne: hvornår en hændelse åbnes, lukkes og eskaleres, pr. hændelsestype for alle services, et miljø eller én service.
**Brug det når:** opgaven skal læse eller ændre alarmregler.
**Brug det ikke til:** valg af den regel, der gælder for en service (det er `IncidentRules.ResolveRule`).
**Tabeller/filer:** `AlarmRules`. `AlarmRuleSeeder` opretter én standardregel pr. hændelsestype med scope Alle services og faste id'er.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle regler med servicens navn og miljø, sorteret efter type og scope. |
| `GetByIdAsync(Guid id)` | Én regel, eller `null`. |
| `CreateAsync(SaveAlarmRuleDto dto)` | Opretter en regel. `Duplicate`, når der allerede er en regel for samme type og scope (unikt indeks). |
| `UpdateAsync(Guid id, SaveAlarmRuleDto dto, Guid expectedStamp)` | Retter prioritet, grænser, eskalering, modtagere og om reglen er slået til. `Concurrency`, når `ConcurrencyStamp` er ændret. Type og scope ændres ikke. |
| `DeleteAsync(Guid id)` | Sletter en regel for et miljø eller en service. `Protected` for standardreglerne. |

## Faldgruber
- Standardreglerne (scope Alle services) kan rettes og slås fra, men ikke slettes, så `ResolveRule` altid finder en regel.
- `Recipients` er normaliseret af `AlarmManager` (`EmailListHelper`, adskilt af "; ").
