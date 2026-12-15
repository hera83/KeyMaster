# Incidents (repository)

**Formål:** alarmernes hændelser med de berørte endpoints, tidslinjen og outboxen med notifikationer, der venter på at blive sendt.
**Brug det når:** opgaven handler om at åbne, opdatere, løse, kvittere, kommentere eller vise hændelser.
**Brug det ikke til:** reglerne for, hvornår en hændelse åbnes (det er `IncidentRules` i `managers/Incidents/`), eller alarmregler (`IAlarmRuleRepository`).
**Tabeller/filer:** `Incidents` (én pr. hændelse med løbenummer, `DedupKey` og status), `IncidentEndpoints` (endpoints i hændelsen), `IncidentEvents` (tidslinjen, også kvitteringer og driftskommentarer) og `OutboxEvents` (notifikationer til step 14).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetActiveAsync()` | Alle hændelser, der ikke er løst, med endpoints. |
| `GetUsedSourceRefsAsync(AlarmEventType eventType, IReadOnlyCollection<string> sourceRefs)` | De af `sourceRefs`, der allerede har givet en hændelse af typen (aktiv eller løst). Bruges til MCP-katalog ændret, så samme katalog kun giver én hændelse. |
| `SaveAsync(SaveIncidentDto dto)` | Opretter (`Id` = `null`) eller opdaterer hændelsen med endpoints, nye linjer i tidslinjen og nye outbox-hændelser i én transaktion. En ny hændelse får næste nummer. `Duplicate`, når en aktiv hændelse med samme `DedupKey` allerede findes (det unikke filtrerede indeks), og `NotFound`, når en opdateret hændelse er væk. |
| `SearchAsync(SearchIncidentsDto search)` | Én side hændelser med filter på tekst, status, type, miljø og synlige services, nyeste først. |
| `CountAsync(List<Guid>? visibleServiceIds, bool includeGlobal, DateTime resolvedSince)` | Antal åbne, kvitterede og løste siden `resolvedSince` (KPI'erne på siden Alarmer). |
| `GetByIdAsync(Guid id)` | Én hændelse med endpoints, eller `null`. |
| `GetDetailsAsync(Guid id)` | Hændelsen med tidslinje og outbox, eller `null`. |
| `AcknowledgeAsync(Guid id, NewIncidentEventDto acknowledgement)` | Kvitterer atomisk en åben hændelse og skriver linjen i tidslinjen. `NotOpen`, når den allerede er kvitteret eller løst. |
| `AddCommentAsync(Guid id, NewIncidentEventDto comment)` | Tilføjer en driftskommentar til tidslinjen. `false`, hvis hændelsen ikke findes. |
| `DeleteResolvedBeforeAsync(DateTime cutoff, keepSourceRefs)` | Driftshistorik (retention): sletter løste hændelser, der er løst før `cutoff`, med endpoints, tidslinje og behandlede outbox-hændelser. Hændelsen med det højeste nummer beholdes, så numrene aldrig bruges igen, og hændelser med ubehandlede outbox-hændelser eller en `SourceRef` i `keepSourceRefs` (det seneste MCP-katalog) beholdes. Returnerer antallet. |

## Faldgruber
- `DedupKey` er `service:{id:N}:{type}` eller `global:{type}`. Indekset er unikt for hændelser, der ikke er løst, så der kan kun være én aktiv hændelse pr. nøgle. Løste hændelser beholder nøglen.
- `SaveAsync` skriver i fire tabeller i én transaktion (bevidst afvigelse, se projektfilen). Tidslinjen og outboxen kan kun tilføjes, aldrig rettes.
- Et nyt berørt endpoint på en eksisterende hændelse tilføjes med `IncidentEndpoints.AddRange` i `SaveAsync`. Det har allerede et `Id` fra `EntityBase`, så EF ellers tror, rækken findes, og laver en UPDATE, der rammer 0 rækker, så hele evalueringen fejler.
- Tekst fra services (beskeder) er redigeret med `SecretRedactor` og afkortet i mapperen, før den gemmes.
- Outboxen læses først af notifikationerne i step 14. `Payload` er JSON uden hemmeligheder.
