# AuditEntries (repository)

**Formål:** revisionsloggen: hvem gjorde hvad, hvornår, med hvilket resultat.
**Brug det når:** en administrativ handling eller et sikkerhedsrelevant forsøg skal registreres, eller loggen skal vises. Skriv via `IAuditTrail` i `infrastructure/Audit/`, som udfylder aktør og korrelations-id.
**Brug det ikke til:** teknisk logging (det er Serilog og `log.db`).
**Tabeller/filer:** `AuditEntries`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AddAsync(CreateAuditEntryDto dto)` | Tilføjer en linje med tidspunktet fra `TimeProvider`. Fritekstfelterne redigeres med `SecretRedactor` og afkortes til kolonnernes længde. |
| `SearchAsync(SearchAuditEntriesDto search)` | Filter på tekst, handling, resultat, aktør, service og UTC-interval. Nyeste først, højst 200 pr. side. |
| `ExportAsync(SearchAuditEntriesDto search, int maxRows)` | Samme filter som `SearchAsync` uden paging: nyeste først og højst `maxRows` linjer (loftet `MaxExportRows` er 50.000). `TotalCount` er antallet uden loft, så kalderen kan se, om eksporten er afkortet. Bruges af Eksportér CSV. |
| `GetByIdAsync(Guid id)` | Én linje, eller `null`. |
| `DeleteOlderThanAsync(DateTime cutoff)` | Sletter linjer, der er sket før `cutoff` (retention, `Retention:AuditDays` eller Administration → Generelt). Kun `RetentionManager` kalder den, og den skriver selv antallet i revisionsloggen. |

## Faldgruber
- Der er bevidst ingen metoder til at rette eller slette enkelte linjer. `KeyMasterDbContext` afviser også ændring og sletning af linjer gennem `SaveChangesAsync`. Linjer slettes kun samlet efter opbevaringstiden med `DeleteOlderThanAsync` (mindst 90 dage).
- Gem aldrig IP-adresser, rå headere, request-bodies eller persondata fra eksterne systemer.
- `ActorName` ved mislykket login er det brugernavn, der blev skrevet. Det redigeres også, fordi brugere af og til skriver adgangskoden i brugernavnsfeltet.
