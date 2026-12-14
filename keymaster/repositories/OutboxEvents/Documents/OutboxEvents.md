# OutboxEvents (repository)

**Formål:** outboxen set fra notifikationerne: hændelser, der skal blive til mails.
**Brug det når:** notifikationerne skal finde ventende hændelser og markere dem som behandlet, eller når KeyManager skal melde, at en nøgle er fornyet eller tilbagekaldt.
**Brug det ikke til:** at skrive hændelser om driftshændelser (`IncidentRepository.SaveAsync` skriver dem i samme transaktion som hændelsen) eller mailkøen (`NotificationJobs`).
**Tabeller/filer:** `OutboxEvents` (læser også `Incidents`, `IncidentEndpoints` og `Services`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `AddAsync(CreateOutboxEventDto dto)` | Gemmer en nøglehændelse (`KeyRenewed` eller `KeyRevoked`). `false`, når `DedupKey` allerede findes. |
| `GetPendingAsync(int max)` | De ældste hændelser, der ikke er behandlet, med hændelsens nummer, status, tider og grænseflader og servicens navn, miljø og e-mail. |
| `MarkProcessedAsync(Guid id, DateTime processedAt, string note)` | Markerer hændelsen som behandlet med en kort note. `false`, hvis den allerede var behandlet. |
| `DeleteProcessedBeforeAsync(DateTime cutoff)` | Driftshistorik (retention): sletter hændelser, der er behandlet før `cutoff`. Ubehandlede røres aldrig. Returnerer antallet. |

## Faldgruber
- Behandlingen er idempotent: mails lægges i kø med en `DedupKey` pr. modtager, så en hændelse, der behandles to gange (fx af to instanser), ikke giver dobbelte mails.
- `Payload` er JSON uden hemmeligheder og redigeres med `SecretRedactor`.
