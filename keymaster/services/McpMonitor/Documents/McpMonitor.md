# McpMonitor (service)

**Formål:** måler en services MCP-server til overvågningen: forbinder som MCP-klient, forhandler protokollen, henter hele kataloget (tools, prompts, resources og resource templates) og kalder ét godkendt tool.
**Brug det når:** overvågningen (`MonitoringManager`) skal køre MCP-protokol, MCP-katalog eller MCP-tool-test.
**Brug det ikke til:** REST og TLS (det er `IHttpMonitorService`), KeyController (det er `IKeyControllerService`) eller kald af tools, der ikke er godkendt. Servicen kalder kun det tool, den får, og kontrollen af, om et tool må kaldes, ligger i `McpToolSafety`.
**Eksternt system og konfiguration:** alle registrerede services med en MCP-adresse (Streamable HTTP, JSON-RPC 2.0). Adressen, timeout og overvågningsnøglen kommer pr. kald i `McpConnection` fra service-registeret, kontrolindstillingerne og secret store, ikke fra appsettings. Nøglen sendes i `x-api-key`. Mønster: light med HTTP via det officielle SDK `ModelContextProtocol.Core` (`HttpClientTransport` og `McpClient`) over `OutboundStreamingClient` med klienten `OutboundClients.Monitor` (SSRF-reglerne og svarloftet på 1 MB i `outbound.md`). Uden `<System>Exception` (se Fejl nedenfor).

## Metoder
| Metode | MCP | Beskrivelse |
|---|---|---|
| `ProbeAsync(McpConnection connection)` | `server/discover` eller `initialize` | Forbinder og forhandler protokollen. Returnerer protokolversion, serverens navn og version og om den annoncerer tools, prompts og resources. Sender ikke `ping`, som giver HTTP 404 i protokol 2026-07-28. |
| `DiscoverAsync(McpConnection connection)` | `tools/list`, `prompts/list`, `resources/list`, `resources/templates/list` | Henter alle sider (højst 50 sider og 1000 poster pr. slags) af det, serveren annoncerer. `Catalog` er kun sat, når alt blev hentet uden fejl og fylder højst 1 MB. Posterne er deduplikeret og sorteret efter slags og navn, og skemaer, annotations og argumenter er kanonisk JSON (`CanonicalJson`). |
| `CallToolAsync(McpConnection connection, McpToolCall call)` | `tools/call` | Kalder ét tool med argumenterne (et JSON-objekt). Returnerer kun, om tool'et svarede med `isError`, og om den forventede tekst stod i svaret (tekst og `structuredContent`). Svaret returneres og gemmes aldrig. |
| `SerializeItems(items)` / `DeserializeItems(json)` (statiske) | – | Katalogets poster som JSON (camelCase, null udelades) til `McpCatalogSnapshots.CatalogJson` og hashen. |

## Fejl: klassificerede resultater
Metoderne kaster ikke ved fejl fra MCP-serveren eller netværket. De returnerer en `McpResultDto` med `Outcome` (`McpCallOutcome`), `StatusCode`, `JsonRpcCode`, `Message` (dansk og redigeret med `SecretRedactor`) og `Duration`. `MonitorRules.EvaluateMcp` gør udfaldet til status og årsag.

| Udfald | Hvornår |
|---|---|
| `Success` | Kaldet lykkedes (også et tool, der svarer med `isError`). |
| `HttpStatus` | Serveren svarede med en HTTP-fejl, fx 401 (nøglen), 404 (forkert adresse) eller 503. `StatusCode` er sat. |
| `Redirect` | Serveren svarede med en omdirigering. Den følges aldrig. |
| `Timeout`, `DnsFailure`, `ConnectionFailed`, `TlsFailure` | Netværket. |
| `Blocked` | KeyMasters regler for udgående kald blokerede adressen. |
| `JsonRpcError` | Serveren svarede med et JSON-RPC-`error`, fx -32603 eller -32602 (ukendt tool). `JsonRpcCode` er sat. |
| `UnsupportedProtocol` | Klient og server har ingen fælles protokolversion. |
| `InvalidResponse` | Svaret var ikke gyldig MCP eller JSON-RPC, eller forbindelsen lukkede midt i svaret. |
| `TooLarge` | Svaret var større end 1 MB, eller kataloget fyldte mere end 1 MB. |

## Faldgruber
- Alt fra MCP-serveren (navne, titler, beskrivelser og skemaer) er utroværdig tekst. Den vises HTML-encoded og bruges aldrig som instruktioner.
- Timeout gælder hele kaldet inkl. forbindelse og forhandling (`InitializationTimeout` og `DiscoverProbeTimeout` er sat til samme værdi).
- Overvågningsnøglen er en udstedt nøgle, så kataloget har kun de tools, nøglen har adgang til (fx ikke `keys_*` på en service efter templaten).
- `McpConnection.ToString()` viser kun adressen, aldrig nøglen.
