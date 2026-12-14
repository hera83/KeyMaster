# Mcp (manager)

**Formål:** MCP-kataloget til fanen MCP og tilladelseslisten for tool-tests. Målingerne (protokol, katalog og tool-tests) står i `MonitoringManager`.
**Bruger:** `IServiceRepository`, `IMcpCatalogSnapshotRepository`, `IMcpToolTestRepository`, `IAuditTrail` og `TimeProvider`.
**Kaldes af:** `MonitoringController` (fanen MCP, Inspicér MCP-tool, Se ændringer, Godkend som tool-test og Fjern). Adgangen (`ServiceAccess`, `AdminOnly` og genbekræftelse) kontrolleres i controlleren.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetCatalogAsync(Guid serviceId)` | Det seneste komplette katalog som poster (`Items`), tilladelseslisten og antal ændringer og advarsler de sidste 30 dage, eller `null`, når servicen ikke findes. `Snapshot.CatalogJson` er tom: posterne står i `Items`. |
| `GetToolAsync(Guid serviceId, string toolName)` | Ét tool fra det seneste katalog, dets tool-test og `SafetyProblem` (hvorfor det ikke kan godkendes, eller `null`). `null`, når servicen ikke findes, eller tool'et hverken er i kataloget eller på listen. |
| `GetChangesAsync(Guid serviceId)` | De 200 nyeste ændringer i kataloget. |
| `ApproveToolTestAsync(Guid serviceId, ApproveToolTestDto dto)` | Godkender et tool som tool-test eller erstatter godkendelsen. `NotFound`, når tool'et ikke er i det seneste katalog. `NotSafe`, når det ikke er read-only eller er destruktivt (skrives som afvist i revisionsloggen). `Invalid`, når argumenterne ikke er et JSON-objekt på højst 4000 tegn, eller når argumenterne eller den forventede tekst (højst 500 tegn) ligner en hemmelighed. `LimitReached` ved 5 tool-tests. Ellers `Success` og `mcp.tool_test_approved` i revisionsloggen. |
| `RemoveToolTestAsync(Guid serviceId, string toolName)` | Fjerner tool-testen og skriver `mcp.tool_test_removed`. `NotFound`, når den ikke findes. |

## Faldgruber
- Godkendelsen gælder kun, så længe kataloget markerer tool'et som sikkert. `MonitoringManager` tjekker igen før hvert kald og blokerer testen uden kald, hvis servicen har ændret tool'et.
- Argumenterne gemmes i klartekst i `McpToolTests`. Derfor afvises alt, `SecretRedactor` ville ændre.
- Revisionsloggen gemmer tool-navnet, argumenterne og den forventede tekst (ved en ny godkendelse kun ændringerne). De er kontrolleret for hemmeligheder, før de gemmes.
