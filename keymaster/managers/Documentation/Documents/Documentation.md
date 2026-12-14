# Documentation (manager)

**Formål:** siden Dokumentation: pr. service det hentede OpenAPI-dokument, det seneste MCP-katalog og KeyController-kontrakten med synkronisering, og hentning af OpenAPI-dokumenter (Hent igen).
**Bruger:** `IServiceRepository`, `IApiDocumentRepository`, `IMcpCatalogSnapshotRepository`, `IOpenApiDocsService`, `IAuditTrail` og `TimeProvider`.
**Kaldes af:** `DocumentationController`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetOverviewAsync(ServiceAccessDto access)` | Services med adgang (uden arkiverede) med det hentede OpenAPI-dokument (uden indhold) og det seneste MCP-katalog (uden indhold). |
| `GetServiceAsync(Guid serviceId)` | Servicen uden dokumenter, eller `null`. Sender videre til repositoriet, så controlleren kan kontrollere `ServiceAccess` før Hent igen og Download JSON. |
| `GetOpenApiAsync(Guid serviceId)` | Servicen, det gemte dokument med indhold og dokumentet læst med `OpenApiDocumentParser`, eller `null`, hvis servicen ikke findes. Kalderen kontrollerer `ServiceAccess`. |
| `RefreshOpenApiAsync(Guid serviceId)` | Henter dokumentet fra servicens OpenAPI-adresse og gemmer det (`Fetched` eller `Unchanged`) eller fejlen (`Failed`, det forrige dokument beholdes). `NotFound`, `Archived` og `NoUrl` henter intet. Skriver `service.openapi_fetched` i revisionsloggen med udfaldet. |

## Faldgruber
- Dokumentet hentes kun, når en bruger klikker på Hent igen. Der hentes intet i baggrunden.
- Indholdet er redigeret af servicen og er utroværdig tekst. Vis det kun som tekst.
- MCP-kataloget hentes ikke her. Det kommer fra overvågningen (`MonitoringManager`) og vises kun.
