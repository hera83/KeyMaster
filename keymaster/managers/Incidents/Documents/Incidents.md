# Incidents (manager)

**Formål:** alarmcentralen: vurderer overvågningens tilstand og åbner, opdaterer og løser hændelser, lægger notifikationer i outboxen og viser hændelser, kvitteringer, kommentarer og servicens historik.
**Brug det når:** opgaven handler om hændelser (alarmer) eller fanen Historik på en service.
**Brug det ikke til:** alarmregler og vedligeholdelse (det er `IAlarmManager`) eller selve målingerne (`IMonitoringManager`).
**Bruger:** `IIncidentRepository`, `IAlarmRuleRepository`, `IMaintenanceWindowRepository`, `IServiceRepository`, `IMonitorCheckRepository`, `IMcpCatalogSnapshotRepository`, `ISyncRunRepository`, `IWorkerHeartbeatRepository`, `ILeaseRepository`, `IAuditEntryRepository`, `IAuditTrail`, `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `EvaluateAsync()` | Vurderer alle aktive services og KeyMasters eget hjerteslag under leasen `alarms:evaluate` (2 minutter). `Ran = false`, når en anden kører den. Idempotent: samme tilstand giver ingen ændringer. Kaldes af `AlarmWorker` hvert 10. sekund og af Kør test nu. |
| `SearchAsync(ServiceAccessDto access, SearchIncidentsDto search)` | Én side hændelser for de services, brugeren har adgang til, og KeyMasters egne, med antal åbne, kvitterede og løste (7 dage). |
| `GetByIdAsync(Guid id)` | Én hændelse, eller `null`. |
| `GetDetailsAsync(Guid id)` | Hændelsen med endpoints, tidslinje og outbox. |
| `AcknowledgeAsync(Guid id, IncidentNoteDto note)` | Kvitterer en åben hændelse (stopper eskalering, lukker den ikke) og skriver `incident.acknowledged` i revisionsloggen. |
| `CommentAsync(Guid id, IncidentNoteDto note)` | Tilføjer en driftskommentar (højst 1000 tegn) og skriver `incident.commented`. |
| `GetServiceHistoryAsync(Guid serviceId)` | Fanen Historik: hændelser (åbnet og løst), synkroniseringer og revisionsloggens linjer for servicen, nyeste først, højst 150. |

## Regler
- Reglerne står i `IncidentRules` (rene funktioner, testet i `IncidentRulesTests`): den mest specifikke regel gælder (service, miljø, alle), en slået-fra regel åbner ingen nye hændelser og sender intet, og samtidige fejl på samme service samles i én hændelse pr. type.
- Bygger på `MonitorChecks` (`ConsecutiveFailures`, `ConsecutiveSuccesses`, status og årsag), aldrig på `MonitorResults` (`monitoring.md` regel 7).
- Notifikationer: åbnet (ikke under vedligeholdelse, så sendes den, når vinduet slutter), eskaleret (åben og ikke kvitteret efter reglens minutter) og løst (kun når åbnet blev sendt). De lægges i `OutboxEvents` i samme transaktion som hændelsen.
- Arkiverede services: deres aktive hændelser løses. Pausede services og kladder røres ikke.
- Hændelser lukkes kun af evalueringen. Der er ingen manuel lukning.

## Faldgruber
- To samtidige evalueringer (fx efter et lease-udløb) kan ikke give dubletter: det unikke indeks på `DedupKey` giver `Duplicate`, som tælles i `Skipped`.
- Resuméet bruger reglens grænse ("3 fejl i træk") og ikke den løbende tæller, så hændelsen ikke gemmes ved hver måling.
