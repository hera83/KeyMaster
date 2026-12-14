# Dashboard (manager)

**Formål:** dashboardets tal, lister og grafer og den globale søgning, altid inden for brugerens adgang til services (`ServiceAccessDto`). Manageren læser kun og skriver intet.
**Bruger:** `IServiceRepository`, `IMonitorCheckRepository`, `IMcpToolTestRepository`, `IRemoteKeyRepository`, `IIncidentRepository`, `INotificationJobRepository`, `ISmtpConfigurationRepository`, `IConsumerRepository`, `IWorkerHeartbeatRepository` og `TimeProvider`. Status pr. grænseflade beregnes med de samme rene funktioner som overvågningen (`MonitorStatusBuilder` og `MonitorRules`), og graferne med `DashboardCharts`.
**Kaldes af:** `HomeController` (`Index` og `Live`) og `SearchController`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync(DashboardQueryDto query)` | Tallene, servicetabellen (højst 10, de alvorligste først), de seneste aktive hændelser, kommende udløb og mails (højst 5 og 4), graferne og overvågningens hjerteslag. Filtrene `Environment` og `Group` begrænser alt til de valgte services. Mailkøen er kun med, når `IncludeMail` er sat (rollen kræver `Operations`). |
| `SearchAsync(GlobalSearchDto search)` | Den globale søgning i services, API-nøgler, forbrugere og hændelser med højst `Limit` (8) fund og det samlede antal pr. gruppe. Under 2 tegn giver et tomt resultat, og teksten afkortes til 100 tegn. |

## Definitioner
| Tal | Beregning |
|---|---|
| Registrerede services | Services med adgang, uden arkiverede, efter filtrene. Detaljen tæller services, hvis samlede status er nede (`IsDown`), med forældede målinger og med forældede nøgler. |
| Aktive API-nøgler | Summen af aktive nøgler pr. service (`CountActiveByServiceAsync`, samme regel som `KeyStatus.Active`). Hver nøgle ligger på præcis én service og tælles derfor én gang, også når den har flere forbrugere eller e-mails. |
| Åbne driftsalarmer | Åbne og kvitterede hændelser (`IIncidentRepository.CountAsync`). Uden filter er KeyMasters egne hændelser (fx Overvågningen kører ikke) med, som på siden Alarmer. |
| Nøgler tæt på udløb | Aktive nøgler med udløb inden for vinduet (standard 30 dage, 1-365). Samme søgning som listen API-nøgler med filtret Udløber inden for. |
| Forældede målinger | En aktiv service, hvor en slået-til kontrol med måling er ældre end 3 × interval + timeout + 30 s (`MonitorRules.IsStale`). |
| Forældede nøgler | En aktiv service, hvor synkroniseringen fejler (`KeysStale`). |
| Tilgængelighed | Online + Forringet delt med alle målinger, der ikke er Ukendt, for KeyController, REST (health og testen) og MCP-protokol i perioden. Ikke-konfigurerede kontroller har ingen målinger, og tid uden målinger tæller ikke med. Dækningen er andelen af perioder med mindst én måling. |
| Svartid | Gennemsnittet af de vellykkede målinger (`SuccessDurationMsSum` / antal Online og Forringet). Timeouts tælles for sig. |

## Graferne (`DashboardCharts`)
| Periode | Aggregat | Perioder |
|---|---|---|
| 24 timer | Timeaggregater | 24 × 1 time, den sidste indeholder nu |
| 7 dage | Timeaggregater | 28 × 6 timer (00, 06, 12 og 18 UTC) |
| 30 dage | Døgnaggregater | 30 døgn (UTC) |

KeyController, REST og MCP vises som hver sin serie. Aggregaterne tælles af `MonitorRetentionWorker` hvert 5. minut, så den seneste time kan mangle op til 5 minutters målinger.

## Adgang
- Uden filter bruges brugerens `ServiceAccessDto` direkte, så tallene er de samme som på listerne. Med filter bruges en adgang med kun de valgte services' id'er.
- Søgningen bruger brugerens adgang i alle fire søgninger. Forbrugere vises for alle (som på siden Forbrugere), men deres antal nøgler tæller kun nøgler på services med adgang. Hændelser uden service (KeyMasters egne) er altid med.

## Faldgruber
- Managers må ikke kalde hinanden, så status pr. grænseflade kommer fra de statiske `MonitorStatusBuilder` og `MonitorRules` og ikke fra `IMonitoringManager`. Ret reglerne dér, så overvågningens sider og dashboardet altid viser det samme.
- Manageren læser kun. Den skriver aldrig i revisionsloggen.
