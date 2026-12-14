# Health (manager)

**Formål:** svarer på, om KeyMaster er klar til trafik, og om overvågningens baggrundsjob kører.
**Brug det når:** `HealthController` (`/Health/Ready` og `/Health/Worker`) eller en side skal vide, om appen og overvågningen kører.
**Bruger:** `IHealthRepository` (databasen), `IWorkerHeartbeatRepository` (hjerteslaget), `WorkerSettings` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetReadinessAsync()` | Databasen kan nås og er migreret. Kører baggrundsjob i denne instans (`Workers:Enabled`), skal overvågningen også have givet hjerteslag inden for 90 sekunder. |
| `IsMonitorAliveAsync()` | Overvågningen har givet hjerteslag inden for 90 sekunder, uanset hvilken instans den kører i. |

## Faldgruber
- En ren web-instans (`Workers:Enabled` = `false`) er klar uden hjerteslag. Om baggrundsjobbene kører et andet sted, ses på `/Health/Worker` og på siden Overvågning.
- Lige efter opstart kan `/Health/Ready` svare 503, indtil det første hjerteslag er skrevet (få sekunder).
