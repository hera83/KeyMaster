# MonitorChecks (repository)

**Formål:** overvågningens kontroller (én pr. service og slags), deres målinger og aggregater pr. time og døgn.
**Brug det når:** opgaven handler om at planlægge, køre, vise eller rydde op i overvågningen.
**Brug det ikke til:** servicens registrering (det er `IServiceRepository`) eller jobbets hjerteslag (`IWorkerHeartbeatRepository`).
**Tabeller/filer:** `MonitorChecks` (indstillinger, plan, lease og seneste resultat), `MonitorResults` (rå målinger) og `MonitorAggregates` (pr. time og døgn). Læser `Services` for at finde services uden kontroller og aktive services.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetServiceIdsMissingChecksAsync(int kindCount, int limit)` | Services, der har færre end `kindCount` kontroller. |
| `AddMissingAsync(IReadOnlyCollection<NewMonitorCheckDto> checks)` | Opretter de kontroller, der ikke findes. Samtidige forsøg fanges af det unikke indeks og giver 0. |
| `GetByIdAsync(Guid id)` | Én kontrol, eller `null`. |
| `GetByServiceAsync(Guid serviceId)` | Servicens kontroller sorteret efter slags. |
| `GetByServicesAsync(IReadOnlyCollection<Guid> serviceIds)` | Kontrollerne for flere services. |
| `GetDueIdsAsync(DateTime now, int limit)` | Kontroller, der skal køre: slået til, servicen er aktiv, forfalden og uden gyldig lease. |
| `TryClaimAsync(Guid id, string owner, DateTime now, DateTime leaseUntil, bool ignoreSchedule)` | Tager leasen atomisk (ExecuteUpdate). `ignoreSchedule` bruges af Kør test nu. |
| `CompleteAsync(Guid id, string owner, CompleteMonitorCheckDto dto)` | Gemmer resultatet, næste kørsel og målingen og slipper leasen i én transaktion, kun hvis `owner` stadig har leasen. `false`, hvis leasen er tabt. Tæller `ConsecutiveFailures` op ved fejl og `ConsecutiveSuccesses` op ved Online og Forringet, og nulstiller den anden. Alarmerne bygger på de to tællere. |
| `ReleaseAsync(Guid id, string owner)` | Slipper leasen uden at gemme noget. |
| `UpdateSettingsAsync(Guid id, MonitorCheckSettingsDto dto, DateTime? nextRunAt)` | Gemmer Kontrolindstillinger og evt. ny næste kørsel. |
| `GetRecentResultsAsync(Guid serviceId, MonitorCheckKind? kind, int count)` | De seneste målinger (højst 500), nyeste først. |
| `GetEarliestResultAtAsync()` | Den ældste måling. |
| `GetLatestAggregateStartAsync(MonitorPeriod period)` | Starten af det nyeste aggregat. |
| `SummarizeHourAsync(DateTime hourStart)` | Tæller timens målinger pr. kontrol i databasen. |
| `SummarizeDayAsync(DateTime dayStart)` | Lægger døgnets timeaggregater sammen pr. kontrol. |
| `ReplaceAggregatesAsync(MonitorPeriod period, DateTime periodStart, …)` | Erstatter periodens aggregater i én transaktion. |
| `GetAggregatesAsync(IReadOnlyCollection<Guid> serviceIds, MonitorPeriod period, DateTime from)` | Aggregater fra og med `from`. |
| `DeleteResultsBeforeAsync(DateTime before)` | Retention for målinger. |
| `DeleteAggregatesBeforeAsync(MonitorPeriod period, DateTime before)` | Retention for aggregater. |

## Faldgruber
- Tællingen i aggregaterne: `Online` og `Degraded` er oppe, `Unknown` er Ukendt (fx blokeret eller manglende nøgle), og `Failed` er resten (Offline, Afvist, Findes ikke og Protokolfejl). `Timeouts` tæller årsagen Timeout. Svartider summeres kun for målinger, der var oppe.
- En kørsel, der ikke blev til noget (annulleret, tabt lease), gemmer intet og tæller aldrig som succes.
- `CompleteDto.Record = false` (Ikke konfigureret) opdaterer kun status og plan og laver ingen måling, så den ikke trækker tilgængeligheden ned.
- Tider er UTC. SQLite gemmer dem som tekst, der sorterer korrekt.
- Rækkerne slettes med servicen (cascade). Kontroller oprettes af `MonitoringManager`, ikke ved registreringen.
