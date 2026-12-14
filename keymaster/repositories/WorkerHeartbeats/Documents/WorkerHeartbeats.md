# WorkerHeartbeats (repository)

**Formål:** baggrundsjobbenes hjerteslag, så web-delen og `/Health/Ready` kan se, om overvågningen kører, også når jobbet kører i en anden instans.
**Brug det når:** et baggrundsjob skal melde, at det lever, eller en side skal vise, om det gør.
**Brug det ikke til:** låse (det er `ILeaseRepository`).
**Tabeller/filer:** `WorkerHeartbeats` med unikt `Name`, `Instance`, `StartedAt` og `BeatAt`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `BeatAsync(string name, string instance, DateTime startedAt, DateTime beatAt)` | Gemmer hjerteslaget (opretter rækken første gang). Den seneste instans vinder. |
| `GetAsync(string name)` | Det seneste hjerteslag, eller `null`. |

## Faldgruber
- Navne: `monitor` (`MonitoringSettings.HeartbeatName`, step 10).
- Tiden kommer fra kalderen (`TimeProvider`), så testene kan lade et hjerteslag blive forældet.
