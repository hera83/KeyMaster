# HttpMonitor (service)

**Formål:** måler en services REST-grænseflade og TLS-certifikat til overvågningen: én GET med statuskode, HTTP-version og svartid, eller et kig på certifikatet uden at sende en HTTP-request.
**Brug det når:** overvågningen (`MonitoringManager`) skal kontrollere REST health, REST-testen med overvågningsnøglen eller TLS.
**Brug det ikke til:** KeyController (det er `IKeyControllerService`), MCP (det er `IMcpMonitorService`) eller noget, der ændrer data. Den sender kun GET.
**Eksternt system og konfiguration:** alle registrerede services. Adressen, timeout og evt. overvågningsnøglen kommer pr. kald (`HttpProbeRequest`) fra service-registeret og kontrolindstillingerne, ikke fra appsettings. Kaldene går gennem den udgående klient `OutboundClients.Monitor` (højst 15 sekunder, SSRF-reglerne i `outbound.md`) og TLS gennem `OutboundTlsInspector` med formålet `Monitor`. Mønster: light med HTTP via `IHttpClientFactory`, uden `<System>Exception` (se Fejl nedenfor).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `GetAsync(HttpProbeRequest request)` | `GET {url}` | Sender én GET og læser kun headers (`ResponseHeadersRead`), så store svar ikke hentes. Overvågningsnøglen sendes i `x-api-key`, når den er givet. Timeout er det mindste af anmodningens og klientens. |
| `InspectCertificateAsync(Uri url, TimeSpan timeout)` | TLS-forbindelse til `{url}`s vært og port | Forhandler TLS og læser certifikatets udløb (`NotAfterUtc`), subject, udsteder, fejl (`SslPolicyErrors`) og protokol. Sender ingen HTTP. Kræver https. |
| `DescribeErrors(SslPolicyErrors errors)` (statisk) | – | Dansk tekst for certifikatfejl. |

## Fejl: klassificerede resultater
Metoderne kaster ikke ved fejl fra servicen eller netværket. De returnerer `HttpProbeResultDto`/`TlsProbeResultDto` med `Outcome` (`HttpProbeOutcome`), `Message` (dansk og altid redigeret med `SecretRedactor`) og `Duration`. Overvågningen oversætter udfaldet til en status med `MonitorRules`.

| Udfald | Hvornår |
|---|---|
| `Responded` | Servicen svarede med en statuskode (også 4xx og 5xx). `StatusCode` og `HttpVersion` er sat. |
| `Timeout` | Intet svar inden for timeout. |
| `DnsFailure` | Værtsnavnet kunne ikke slås op. |
| `ConnectionFailed` | Forbindelsen kunne ikke oprettes eller blev afbrudt. |
| `TlsFailure` | TLS-forhandlingen mislykkedes (fx ugyldigt certifikat ved GET). |
| `Redirect` | Servicen svarede med en omdirigering (3xx). Den følges aldrig. `StatusCode` er sat. |
| `Blocked` | KeyMasters regler for udgående kald blokerede adressen (se `outbound.md`). |

Et ugyldigt certifikat ved `InspectCertificateAsync` er ikke en fejl i metoden: udfaldet er `Responded`, og `Errors` siger, hvad der er galt.

## Faldgruber
- `HttpProbeRequest.ToString()` viser aldrig nøglen, og `ApiKey` er `internal`. Læg aldrig nøglen i en besked eller log.
- Kald kun REST-testen med en sti på samme vært som REST-adressen (`MonitorTargets` sørger for det), så overvågningsnøglen aldrig sendes til en anden vært.
- Certifikatets tilbagekaldelse kontrolleres ikke (ingen netværkskald til CRL/OCSP fra overvågningen).
