# Alarms (manager)

**Formål:** alarmregler og vedligeholdelsesvinduer med validering og revisionslog.
**Brug det når:** opgaven skal vise, oprette, rette eller slette alarmregler, eller planlægge og afslutte vedligeholdelse.
**Brug det ikke til:** hændelser (det er `IIncidentManager`).
**Bruger:** `IAlarmRuleRepository`, `IMaintenanceWindowRepository`, `IServiceRepository`, `IAuditTrail`, `DisplayTimeZone`, `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetRulesAsync()` | Alle regler. |
| `GetRuleAsync(Guid id)` | Én regel, eller `null`. |
| `GetServicesAsync(ServiceAccessDto access)` | Services med adgang, der ikke er arkiveret (til valg af scope). |
| `GetServiceAsync(Guid id)` | Én service, eller `null`. |
| `CreateRuleAsync(SaveAlarmRuleDto dto)` | Opretter en regel for et miljø eller en service. `Invalid` med feltet og beskeden, `Duplicate`, når reglen findes. Skriver `alarm_rule.created`. |
| `UpdateRuleAsync(Guid id, SaveAlarmRuleDto dto, Guid expectedStamp)` | Retter en regel. `Concurrency` ved samtidige ændringer. Skriver `alarm_rule.updated` med ændringerne. |
| `DeleteRuleAsync(Guid id, string reason)` | Sletter en regel for et miljø eller en service. `Protected` for standardreglerne. Skriver `alarm_rule.deleted` med begrundelsen. |
| `GetMaintenanceAsync(ServiceAccessDto access)` | Aktive, planlagte og afsluttede vinduer (30 dage), som brugeren har adgang til. |
| `GetMaintenanceWindowAsync(Guid id)` | Ét vindue, eller `null`. |
| `CreateMaintenanceAsync(CreateMaintenanceWindowDto dto)` | Planlægger et vindue (slut efter start og i fremtiden, start højst 24 timer tilbage, højst 30 dage). Skriver `maintenance.created`. |
| `EndMaintenanceAsync(Guid id, string endedBy, string reason)` | Afslutter et aktivt vindue nu eller aflyser et planlagt. `AlreadyEnded`, når det er slut. Skriver `maintenance.ended` med begrundelsen. |

## Grænser
| Felt | Grænse |
|---|---|
| Fejl i træk og raske i træk | 1-20 |
| Eskalering | 5-1440 minutter, eller ingen |
| Dage før udløb (kun TLS-certifikat) | 1-90 |
| Modtagere | Højst 20 gyldige e-mails |

## Faldgruber
- Overvågningen kører ikke har kun standardreglen (scope Alle services).
- `ScopeText` er den fælles tekst for scope ("Alle services", "Miljøet X" eller "Navn (Miljø)"), som siderne også bruger.
- Adgangen til scopet kontrolleres af controlleren (`MaintenanceController`): alle services kræver adgang til alle, et miljø adgang til miljøet og en service `ServiceAccess`.
