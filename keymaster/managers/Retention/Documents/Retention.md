# Retention (manager)

**Formål:** sletter data, der er ældre end opbevaringstiderne under **Administration → Generelt**: revisionsloggen, mailhistorikken og driftshistorikken (synkroniseringer, løste hændelser, behandlede outbox-hændelser og MCP-ændringer).
**Brug det når:** `RetentionWorker` rydder op (hver time, første gang 2 minutter efter start).
**Brug det ikke til:** overvågningens målinger og aggregater. Dem rydder `MonitoringManager` (`MonitorRetentionWorker`) efter de samme indstillinger.
**Bruger:** `IAuditEntryRepository`, `INotificationJobRepository`, `ISyncRunRepository`, `IIncidentRepository`, `IOutboxEventRepository`, `IMcpCatalogSnapshotRepository`, `SystemSettingsProvider`, `IAuditTrail` og `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `RunAsync()` | Sletter revisionslog ældre end `retention.audit_days` (standard 730 dage), færdige mails ældre end `retention.mail_days` (365) og driftshistorik ældre end `retention.history_days` (365). Returnerer antal pr. område (`DataRetentionResultDto`) og skriver antallet i revisionsloggen (`retention.deleted`), når noget er slettet. |

## Faldgruber
- Revisionsloggen kan kun slettes her. `KeyMasterDbContext.SaveChangesAsync` kaster stadig, hvis en linje ændres eller slettes gennem change trackeren, og `DeleteOlderThanAsync` er den eneste vej (`ExecuteDelete`).
- Opbevaringstiden for revisionsloggen er mindst 90 dage, så en administrator ikke kan slette loggen over sine egne handlinger med det samme.
- Hændelsen med det højeste nummer og hændelser om det seneste MCP-katalog beholdes, så numrene ikke bruges igen, og kataloget ikke giver en ny hændelse.
- Mails, der venter, sendes eller skal prøves igen, slettes aldrig, uanset alder.
