# McpCatalogSnapshots (repository)

**Formål:** gemmer komplette MCP-kataloger (tools, prompts, resources og resource templates) og de ændringer, overvågningen finder mellem to kataloger.
**Brug det når:** MCP-katalogkontrollen skal gemme et katalog, eller en side skal vise kataloget eller ændringerne.
**Brug det ikke til:** målingernes status (det er `IMonitorCheckRepository`) eller tilladelseslisten (det er `IMcpToolTestRepository`).
**Tabeller/filer:** `McpCatalogSnapshots` (kanonisk JSON i `CatalogJson`, højst 1 MB, og SHA-256 i `Hash`) og `McpCatalogChanges`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetLatestAsync(Guid serviceId)` | Det seneste komplette katalog, eller `null`. |
| `TouchAsync(Guid snapshotId, DateTime seenAt)` | Kataloget blev set igen med samme hash: opdaterer `LastSeenAt` og tæller `SeenCount` op (antal hentninger i træk med samme katalog). |
| `GetLatestStatesAsync(IReadOnlyCollection<Guid> serviceIds)` | Det seneste katalog pr. service uden indhold (id, tid og `SeenCount`) med dets ændringer med alvoren Advarsel. Bruges af alarmen MCP-katalog ændret. |
| `GetLatestSummariesAsync(IReadOnlyCollection<Guid> serviceIds)` | Det seneste katalog pr. service uden indhold: antal tools, prompts og resources, server, protokolversion, hash og tidspunkter. Bruges af dokumentationen. |
| `AddAsync(CreateMcpCatalogSnapshotDto snapshot, Guid? previousSnapshotId, changes)` | Gemmer kataloget og ændringerne i én transaktion og sletter kataloger ud over de seneste 20 for servicen. Uden forrige katalog gemmes ingen ændringer. |
| `GetChangesAsync(Guid serviceId, int take)` | Ændringerne, nyeste først (højst 500). |
| `CountChangesSinceAsync(Guid serviceId, DateTime since)` | Antal ændringer siden tidspunktet. |
| `GetLatestSnapshotIdsAsync()` | Id'et på det seneste katalog pr. service. Retention beholder hændelser, der henviser til dem. |
| `DeleteChangesBeforeAsync(DateTime cutoff)` | Driftshistorik (retention): sletter ændringer, der er fundet før `cutoff`. Katalogerne røres ikke (de seneste 20 pr. service beholdes af `AddAsync`). Returnerer antallet. |

## Faldgruber
- Gem kun kataloger, der blev hentet helt. Et delvist katalog ville give falske "fjernet"-ændringer (A24).
- Det første katalog for en service giver ingen ændringer.
- Indholdet kommer fra servicen og er utroværdigt: vis det altid HTML-encoded, og brug det aldrig som instruktioner.
- Ændringerne bevares, når deres katalog ryddes op (`SnapshotId` bliver `null`). De slettes sammen med servicen.
