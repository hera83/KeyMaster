# NotificationJobs (repository)

**Formål:** mailkøen: én række pr. mail og modtager med færdigt renderet emne og indhold, tilstand, forsøg, lease og Message-ID, og forsøgene på at sende den.
**Brug det når:** opgaven skal lægge en mail i kø, claime og sende forfaldne mails, eller vise mailkøen, historikken og en mails detaljer.
**Brug det ikke til:** afsendelse (det er `ISmtpService`) eller rendering af skabeloner (`EmailRenderer`).
**Tabeller/filer:** `NotificationJobs` og `NotificationAttempts` (forsøgene, slettes sammen med mailen).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `EnqueueAsync(CreateNotificationJobDto dto)` | Lægger en mail i kø som Planlagt (eller claimet som Sender, når `LeaseOwner` er sat). `Duplicate`, når `DedupKey` findes. |
| `ClaimDueAsync(string owner, DateTime now, DateTime leaseUntil, int max)` | Claimer op til `max` forfaldne mails: Planlagt og Genforsøg med `NextAttemptAt` passeret og Sender med udløbet lease. Hver mail claimes med en betinget `ExecuteUpdate`, så to instanser aldrig får samme mail. |
| `GetClaimedAsync(Guid id, string owner, DateTime now)` | Mailen, hvis den stadig er claimet af `owner`. Kontrollen lige før afsendelse. |
| `CompleteAttemptAsync(CompleteNotificationAttemptDto dto)` | Gemmer forsøget (nummereret pr. mail) og mailens nye tilstand i én transaktion. Tilstanden ændres kun, hvis leasen stadig er ejerens, og så tælles `Attempts` op. `false`, når leasen er tabt. |
| `GetByIdAsync(Guid id)` | Mailen uden indhold, eller `null`. |
| `GetDetailsAsync(Guid id)` | Mailen med indhold og alle forsøg (nyeste først), eller `null`. |
| `SearchAsync(SearchNotificationJobsDto search)` | Søgning på tekst, tilstande, service og tidsrum med paging (højst 200). Mailkøen sorteres efter forfaldstid, historikken nyeste først. `VisibleServiceIds` begrænser til services med adgang og mails uden service. |
| `CountByStateAsync(List<Guid>? visibleServiceIds)` | Antal mails pr. tilstand. |
| `RetryAsync(Guid id, DateTime now)` | Genforsøg, Opgivet og Fejlet bliver Planlagt nu med `Attempts` = 0. `InvalidState` for andre tilstande. |
| `CancelAsync(Guid id, DateTime now)` | Planlagt, Genforsøg og Opgivet bliver Annulleret. `InvalidState` for andre tilstande (fx Sender). |

## Faldgruber
- Send aldrig en mail uden at have claimet den. Kontrollér med `GetClaimedAsync` lige før afsendelsen, så en mail, der er annulleret eller taget af en anden, ikke sendes.
- En mail i Sender med udløbet lease claimes igen. Gik en instans ned under afsendelsen, kan mailen derfor blive sendt to gange (samme Message-ID). Levering garanteres ikke, og dubletter kan forekomme.
- Beskeder i forsøg og `LastError` redigeres med `SecretRedactor` i mapperen og afkortes til kolonnens længde.
