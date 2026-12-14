# ApiDocuments (repository)

**Formål:** servicernes OpenAPI-dokumenter, som KeyMaster har hentet fra servicens OpenAPI-adresse. Én række pr. service med indholdet (redigeret for secrets), hash, metadata, tidspunkter og seneste fejl.
**Brug det når:** dokumentationen skal vise eller gemme et hentet OpenAPI-dokument.
**Brug det ikke til:** selve hentningen (det er servicen `OpenApiDocs`) eller MCP-kataloget (`McpCatalogSnapshots`).
**Tabeller/filer:** `ApiDocuments`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByServiceIdAsync(Guid serviceId)` | Servicens dokument med indhold, eller `null`, hvis der aldrig er forsøgt hentet et. |
| `GetSummariesAsync(IReadOnlyCollection<Guid> serviceIds)` | Dokumenterne uden indhold (til oversigten). |
| `SaveFetchedAsync(Guid serviceId, SaveFetchedApiDocumentDto dto)` | Gemmer et hentet dokument og nulstiller fejlen. `true`, når indholdet er nyt eller har fået en ny hash. Ellers opdateres kun `FetchedAt` og `LastAttemptAt`. |
| `SaveFailedAsync(Guid serviceId, string sourceUrl, string error, DateTime attemptedAt)` | Gemmer en mislykket hentning. Det forrige dokument beholdes. |

## Faldgruber
- `Content` er utroværdig tekst fra servicen. Den redigeres med `SecretRedactor`, før den gemmes, og vises kun som tekst (Razor HTML-encoder). Vis den aldrig med `Html.Raw`.
- `ContentHash` er hashen af det hentede dokument før redigering, så en ændring på servicen kan ses, selv om redigeringen ændrer teksten.
- Rækken oprettes ved første forsøg. To samtidige første forsøg fanges af det unikke indeks (SQLite-fejl 2067), og det sidste retter rækken.
