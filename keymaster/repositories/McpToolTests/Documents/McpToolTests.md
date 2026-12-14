# McpToolTests (repository)

**Formål:** tilladelseslisten for MCP-tool-tests: de tools, en administrator har godkendt til overvågningens tool-test, med argumenter, forventet tekst og seneste resultat.
**Brug det når:** MCP-tool-testen skal finde de godkendte tests eller gemme et resultat, eller siderne skal vise, godkende eller fjerne en test.
**Brug det ikke til:** kataloget (det er `IMcpCatalogSnapshotRepository`) eller kontrollens samlede status (det er `IMonitorCheckRepository`).
**Tabeller/filer:** `McpToolTests` med unikt (`ServiceId`, `ToolName`).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByServiceAsync(Guid serviceId)` | Servicens tests sorteret efter tool-navn. |
| `GetAsync(Guid serviceId, string toolName)` | Én test, eller `null`. |
| `CountEnabledAsync(IReadOnlyCollection<Guid> serviceIds)` | Antal tests, der er slået til, pr. service (services uden tests er ikke med). |
| `SaveAsync(SaveMcpToolTestDto dto)` | Opretter eller erstatter godkendelsen og nulstiller det seneste resultat. |
| `DeleteAsync(Guid serviceId, string toolName)` | Fjerner testen. `true`, hvis den fandtes. |
| `RecordRunAsync(Guid id, McpToolTestRunDto run)` | Gemmer status, årsag, forklaring og varighed for seneste kørsel. |

## Faldgruber
- Godkendelse og fjernelse sker kun via `McpManager`, som kontrollerer rolle, genbekræftelse og kataloget og skriver i revisionsloggen.
- Svaret fra tool'et gemmes aldrig, kun status og en kort forklaring.
- Argumenterne må ikke indeholde nøgler eller persondata. De vises på siden og i revisionsloggen.
