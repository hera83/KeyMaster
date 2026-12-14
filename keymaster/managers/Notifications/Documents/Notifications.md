# Notifications (manager)

**Formål:** mailreglerne for nøgler (standard, service og nøgle), påmindelser om udløb og mails ud fra outboxen (hændelser og nøglehændelser). Mails lægges i kø med `MailComposer` og sendes af mailkøen (`MailManager`).
**Bruger:** `INotificationProfileRepository`, `IRemoteKeyRepository`, `IServiceRepository`, `INotificationJobRepository`, `IEmailTemplateRepository`, `IOutboxEventRepository`, `IAuditTrail`, `MailSettings`, `DisplayTimeZone`, `TimeProvider` og `ILogger`. Rene regler i `ExpirySchedule` (tidspunkter og aktuelt trin) og `NotificationRecipients` (modtagere).
**Kaldes af:** `NotificationRulesController`, `ServicesController` (Mailregler), `ApiKeysController` (Mailregler), `ExpirySchedulerWorker` og `OutboxDispatcherWorker`.

## Regler og arv
- Tabellen `NotificationProfiles` har én række pr. scope: `global` (seedes med faste værdier), `service:{id}` og `key:{id}` (unik `ScopeKey`).
- Den mest specifikke regel gælder helt: nøglens, ellers servicens, ellers standarden (`Resolve`). Der flettes ikke felter.
- Regeltilstand for en service og en nøgle: **Arv** (ingen række, `SaveRuleAsync` sletter den), **Overskriv** (`Enabled` = true) eller **Slået fra** (`Enabled` = false, ingen mails om nøglerne). Standarden kan ikke slås fra.
- Driftsteamets adresser (`OperationsRecipients`) står kun på standarden og gælder overalt.
- Validering (`Validate`): påmindelser 1-365 dage, højst 10, eskalering 1-365 eller tom, højst 20 gyldige adresser pr. felt. Fejl har feltets navn.
- Ændringer skrives i revisionsloggen (`notification_rule.updated`, målet "Mailregler") med servicens id, når reglen gælder en service eller nøgle. Efter gem planlægges påmindelserne igen.

## Påmindelser om udløb
- Udløbsdatoen er den sidste dato, nøglen virker, i `KeyMaster:TimeZone`. Påmindelsen N dage før sendes kl. 08:00 lokal tid på datoen minus N dage, også over sommertid. Findes klokkeslættet ikke, flyttes det en time. Mailen ved udløb sendes på selve udløbstidspunktet (A32).
- Kun det aktuelle trin lægges i kø: det seneste trin, der er nået. Påmindelser før udløb gælder kun før udløbet, og mailen ved udløb kun i 7 dage (A16).
- Kun aktive, ikke tilbagekaldte nøgler med udløb på aktive eller pausede services får påmindelser (`RemoteKeyMapper.CanGetRemindersExpression`). Nøgler uden udløb får ingen (A14).
- DedupKey er `key:{id}:r{revision}:{trin}` (`d30` eller `expired`) plus en hash af modtageren. Samme trin lægges derfor aldrig i kø to gange (A12), og én mail pr. trin og modtager (A11).
- Forældede påmindelser annulleres med fejlkoden `mail.superseded`: når revisionen er ændret (fornyelse, A13), nøglen ikke længere kan få påmindelser (deaktiveret, tilbagekaldt, fjernet eller servicen arkiveret), nøglen er udløbet (kun påmindelser før udløb), og når et senere trin er nået. Det sker før hver afsendelse i mailkøen og hver planlægning.
- `ScheduleExpiryAsync` kører hvert 10. minut (`Notifications:ExpiryIntervalSeconds`, `ExpirySchedulerWorker`, første gang efter 30 sekunder) og efter gemte regler.

## Modtagere (`NotificationRecipients`)
- Ejer: nøglens e-mail, ellers forbrugerens primære. Sekundær: nøglens sekundære, ellers forbrugerens. Serviceansvarlig: servicens e-mail. Driftsteam: standardens adresser. Derudover de ekstra modtagere.
- Eskalering: fra reglens antal dage før udløb og ved udløb får serviceansvarlig og driftsteam også mailen.
- Fejler synkroniseringen (`KeysStale`), får driftsteamet også påmindelserne, og `{{syncNote}}` forklarer, at udløbet er det sidst kendte.
- Uden modtagere går mailen til den serviceansvarlige, ellers til driftsteamet. Dubletter fjernes uden forskel på store og små bogstaver (A15).

## Outboxen
- `DispatchOutboxAsync` behandler de ældste ventende hændelser (højst 50 pr. gang, `OutboxDispatcherWorker` hvert 10. sekund) og markerer hver som behandlet med en note (`ProcessedNote`), fx "1 mail lagt i kø (1 modtager)." eller hvorfor ingen mail blev sendt. En fejl i én hændelse stopper ikke de andre.
- Hændelser (åbnet, eskaleret og løst, A21): modtagerne er alarmreglens modtagere fra payload, ellers servicens ansvarlige og driftsteamet. DedupKey er outboxens.
- Nøglehændelser (`KeyRenewed`, `KeyRevoked` fra `KeyManager`): efter nøglens mailregel (Ved fornyelse, Ved tilbagekaldelse) til de valgte modtagere uden eskalering.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetOverviewAsync(ServiceAccessDto access)` | Standarden og de services og nøgler med egen regel, brugeren har adgang til. |
| `GetRuleAsync(NotificationProfileScope scope, Guid? scopeId)` | Scopets egen regel, den arvede og driftsteamet, eller `null`, hvis servicen eller nøglen ikke findes. |
| `SaveRuleAsync(scope, scopeId, SaveNotificationRuleDto dto, Guid? expectedStamp)` | Validerer og gemmer (Arv sletter), skriver i revisionsloggen og planlægger igen. `Concurrency`, når stemplet ikke passer. |
| `GetKeyPlanAsync(Guid keyId)` | Nøglens gældende regel, trin med tidspunkt, tilstand (Passeret, Aktuelt, Kommende), eskalering og modtagere, hvorfor der evt. ingen sendes, og de seneste 20 mails om nøglen. |
| `ScheduleExpiryAsync(Guid? serviceId)` | Annullerer forældede påmindelser og lægger det aktuelle trin i kø for hver nøgle (alle eller én service). Idempotent. |
| `DispatchOutboxAsync()` | Gør ventende hændelser i outboxen til mails. |

## Faldgruber
- Skriv aldrig i `NotificationJobs` uden om `MailComposer` (og dermed dedup-tjekket).
- Tidspunkter beregnes altid i `DisplayTimeZone`, aldrig i serverens lokale tid.
- Påmindelser bygger på KeyMasters kopi af nøglen. Er kopien forældet, står det i mailen.
