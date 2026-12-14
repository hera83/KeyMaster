# Monitoring (manager)

**Formål:** overvågningen af services: kontroller pr. service, planlægning og kørsel med lease, status pr. grænseflade, tilgængelighed, Kør test nu, Kontrolindstillinger, aggregering og oprydning efter retention.
**Bruger:** `IMonitorCheckRepository`, `IServiceRepository`, `ISecretRepository` (Master Key og overvågningsnøglen lige før kaldet), `IWorkerHeartbeatRepository`, `IKeyControllerService` (`GetAllAsync`), `IHttpMonitorService` (HTTP og TLS), `IAuditTrail`, `MonitoringSettings`, `WorkerSettings`, `TimeProvider` og `ILogger`.
**Kaldes af:** `MonitoringController`, `ServicesController` (`GetInterfaceStatusesAsync`), `MonitorSchedulerWorker` og `MonitorRetentionWorker`.

## Kontroller
Hver service har fire kontroller (`MonitorCheckKind`). De oprettes af `EnsureChecksAsync` (baggrundsjobbet) eller første gang en side eller Kør test nu skal bruge dem, også for kladder. Kun aktive services måles.

| Kontrol | Kalder | Standard | Nøgle |
|---|---|---|---|
| `KeyController` | `GetAll` på KeyController-adressen (kun læsning) | 300 s, timeout 30 s | Master Key |
| `RestHealth` | GET på REST-adressen med forventet status | 60 s, timeout 10 s, 200 | Ingen |
| `RestSynthetic` | GET på REST-adressens server + `Path` | 300 s, timeout 10 s, 200 | Overvågningsnøglen. Uden sti eller nøgle: Ikke konfigureret. |
| `Tls` | Certifikatet på den første https-adresse (KeyController, REST, MCP) | 86400 s, timeout 10 s | Ingen |

Endpointets `TimeoutSeconds` og `ExpectedStatus` er startværdier. Bagefter gælder kontrollens egne indstillinger (`MonitorDefaults`). Grænserne: interval 30-604800 s, timeout 1-30 s for KeyController og 1-15 s for resten (kortere end intervallet), status 100-599 og grænse for langsomt svar 100-60000 ms (standard 2000).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `EnsureChecksAsync(int limit)` | Opretter de manglende kontroller for højst `limit` services. Første kørsel er nu + en tilfældig andel af min(interval, 120 s). |
| `GetDueAsync(int limit)` | Forfaldne kontroller på aktive services, hvis lease er fri. |
| `RunAsync(Guid checkId, string owner, bool manual)` | Tager leasen (timeout + 60 s) og måler. Resultatet, status, `ConsecutiveFailures`, `LastSuccessAt`, certifikatets udløb og næste kørsel gemmes i én transaktion, men kun hvis leasen stadig er ejerens (`LeaseLost` ellers). En afbrudt kørsel frigiver leasen og gemmer intet. `Busy`, hvis en anden har leasen, og `Skipped`, hvis servicen ikke er aktiv. En manuel kørsel ignorerer planen og flytter den ikke. |
| `RunNowAsync(Guid serviceId)` | Kør test nu: alle slåede-til kontroller efter hinanden og en linje i revisionsloggen (`monitor.checks_run`). `NotActive` for kladder, pausede og arkiverede, `Busy`, hvis alle kørte allerede. |
| `BeatAsync(string instance, DateTime startedAt)` | Gemmer hjerteslaget `monitor`. |
| `GetWorkerStatusAsync()` | Om overvågningen kører (hjerteslag inden for 90 s) og om denne instans kører baggrundsjob. |
| `GetOverviewAsync(MonitoringOverviewQueryDto query)` | Siden Overvågning: alle synlige services (ikke arkiverede) med status pr. grænseflade, 24 timesøjler og antal pr. samlet status. Filter på tekst, miljø og samlet status, sorteret efter alvor og navn. |
| `GetServiceMonitoringAsync(Guid serviceId)` | Fanerne Overvågning og REST API og Kontrolindstillinger: kontrollerne, 24 timer og 30 dage, gennemsnitlig svartid og de 50 seneste målinger, eller `null`. |
| `GetInterfaceStatusesAsync(ids)` | Status pr. grænseflade til servicelisten og fanen Overblik. |
| `UpdateCheckSettingsAsync(Guid serviceId, MonitorCheckKind kind, MonitorCheckSettingsDto settings)` | Gemmer Kontrolindstillinger. Felter, kontrollen ikke bruger, nulstilles. `Invalid` med feltfejl, `Unchanged` uden ændringer, ellers køres kontrollen ved næste tik, og ændringen skrives i revisionsloggen (`monitor.settings_changed`). |
| `AggregateAndCleanAsync()` | Tæller målingerne pr. time (højst 48 timer pr. kørsel) og pr. døgn og sletter målinger og timeaggregater efter `Monitoring:RawRetentionDays` og døgnaggregater efter `Monitoring:AggregateRetentionDays`. |

## Status (`MonitorRules`)
| Udfald | Status | Årsag |
|---|---|---|
| Forventet status inden for grænsen | Online | – |
| Forventet status, men langsommere end grænsen | Forringet | `Slow` |
| 429 | Forringet | `RateLimited` |
| 401 eller 403 | Afvist | `Rejected` |
| 404 | Findes ikke | `NotFound` |
| 5xx | Offline | `ServerError` |
| Anden status, omdirigering eller ugyldigt svar | Protokolfejl | `UnexpectedStatus`, `Redirect`, `InvalidResponse` |
| Timeout, DNS, forbindelse eller TLS | Offline | `Timeout`, `DnsFailure`, `ConnectionFailed`, `TlsFailure` |
| Blokeret af SSRF-reglerne | Ukendt | `Blocked` |
| Nøglen mangler i secret store | Ukendt | `MissingCredential` |
| Certifikatet er udløbet / udløber inden for 14 dage | Offline / Forringet | `CertificateExpired` / `CertificateExpiring` |

Visningen (`MonitorRules.Display`): en kladde og en kontrol uden mål er Ikke konfigureret, en pauset eller arkiveret service og en slået-fra kontrol er Pauset, og en måling, der er ældre end 3 × interval + timeout + 30 s, er Ukendt (forældet). Den samlede status er den værste af KeyController, REST og TLS. Ikke konfigureret og Pauset tæller kun, når alle er det. MCP er Ukendt eller Ikke konfigureret og tæller ikke med, indtil MCP-overvågningen findes.

Tilgængeligheden er Online + Forringet delt med alle målinger, der ikke er Ukendt, Ikke konfigureret eller Pauset, af KeyController, REST health og REST-testen.

## Faldgruber
- Resultater gemmes aldrig, hvis leasen er tabt. Så kan en hængende instans ikke overskrive en nyere måling.
- `CompleteAsync` bruger `CancellationToken.None`, så en måling, der er udført, også bliver gemt, når appen lukker.
- Overvågningens målinger skrives ikke i revisionsloggen. Kun Kør test nu og Kontrolindstillinger.
- Hemmelighederne hentes lige før kaldet og lægges aldrig i resultatet. Beskeder fra services redigeres med `SecretRedactor`.
