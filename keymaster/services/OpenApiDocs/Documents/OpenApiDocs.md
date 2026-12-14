# OpenApiDocs (service)

**Formål:** henter en services OpenAPI-dokument fra servicens OpenAPI-adresse og læser det som tekst (titel, versioner og operationer med metode, sti, beskrivelse og linjen `Adgang:`).
**Brug det når:** dokumentationen skal hente eller opdatere en services OpenAPI-dokument.
**Brug det ikke til:** at gemme dokumentet (det er repositoriet `ApiDocuments`) eller MCP-kataloget (`McpMonitor`).
**Eksternt system og konfiguration:** enhver service med et OpenAPI-dokument i JSON (fx templatens `/api/openapi/v1.json`). Adressen står på servicen (`Services.OpenApiUrl`). Ingen konfiguration. Mønster: light med HTTP (`IHttpClientFactory` og klienten `OutboundClients.Docs`).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `FetchAsync(FetchOpenApiRequestDto request)` | `GET <OpenApiUrl>` | Henter og læser dokumentet. Resultatet har `Outcome` (`OpenApiFetchOutcome`), besked, indhold (redigeret), SHA-256 af de hentede bytes, størrelse og det læste dokument. Kaster ikke ved fjerne fejl. |
| `OpenApiDocumentParser.Parse(string content, out string error)` | – | Statisk: læser et gemt dokument igen (bruges af dokumentationens visning). `null` og en dansk fejl, når teksten ikke er OpenAPI eller Swagger i JSON. |

## Faldgruber
- Svaret læses som stream med `ResponseHeadersRead`, så servicen selv håndhæver grænsen for størrelse (Docs-klientens 10 MB eller mindre) og tid (30 sekunder eller mindre, også mens svaret læses). `Content-Length` over grænsen afvises, før noget læses.
- Ingen nøgle sendes. Et dokument bag login kan ikke hentes.
- Omdirigeringer følges aldrig (`Redirect`), og adresser på eget net kræver en tilladt destination med formålet Dokumentation (se `outbound.md`).
- Dokumentet redigeres med `SecretRedactor`, før det læses og returneres. Hashen er af de hentede bytes, så en ændring på servicen kan ses.
- Alle tekster i dokumentet er utroværdige. Parseren fortolker intet som HTML eller markdown og følger ingen `$ref` eller adresser. Kun JSON understøttes, ikke YAML.
- Ingen `OpenApiDocsException`: fejl er forventede og vises på siden (se afvigelserne i projektfilen).
