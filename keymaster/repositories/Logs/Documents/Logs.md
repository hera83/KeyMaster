# Logs (repository)

**Formål:** read-only søgning i Serilogs log-database `app_dbs/log.db`.
**Brug det når:** opgaven skal vise eller søge i appens tekniske log.
**Brug det ikke til:** revisionsloggen over brugernes handlinger (den ligger i `app.db`) eller til at skrive logs (brug `ILogger<T>`).
**Tabeller/filer:** tabellen `Logs` i `app_dbs/log.db` (oprettes af sinken). Læses med ADO.NET, ikke EF Core.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(SearchLogsDto search)` | Søger med filter på level, tekst i den renderede besked og UTC-tidsinterval. Nyeste først, med paging (højst 500 pr. side). Findes `log.db` ikke, returneres et tomt resultat. |

## Faldgruber
- Forbindelsen er read-only. Kun Serilog og `LogCleanupWorker` skriver i `log.db`.
- `Timestamp` er tekst i formatet `yyyy-MM-ddTHH:mm:ss.fff` (UTC), så tidsfiltrene sammenligner tekst.
