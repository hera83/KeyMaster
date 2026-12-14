# AllowedDestinations (repository)

**Formål:** de administrativt godkendte destinationer for udgående kald (SSRF-beskyttelsen): værtsnavne, `*.domæner`, IP-adresser og net (CIDR) med evt. port og formål og om http er tilladt.
**Brug det når:** destinationerne skal vises eller ændres (siden **Tilladte destinationer**) eller læses af `OutboundPolicy`.
**Brug det ikke til:** at afgøre, om et kald er tilladt. Det gør `OutboundPolicy` i `infrastructure/Outbound/`, som også kender de altid blokerede net.
**Tabeller/filer:** `AllowedDestinations`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle destinationer sorteret efter vært og port. Bruges af `OutboundPolicy` ved hvert kald. |
| `GetByIdAsync(Guid id)` | Én destination, eller `null`. |
| `CreateAsync(SaveAllowedDestinationDto dto)` | Opretter, eller `null`, hvis samme vært, port og formål findes. |
| `UpdateAsync(Guid id, SaveAllowedDestinationDto dto)` | `Success` med den rettede destination, `NotFound` eller `Duplicate`. |
| `DeleteAsync(Guid id)` | `true`, hvis rækken fandtes. Virker med det samme, også for åbne forbindelser. |

## Faldgruber
- `Host` skal være normaliseret med `DestinationPattern.TryParse` (små bogstaver, punycode, net-adressen i et CIDR), før den gemmes. Viewmodel-mapperen gør det.
- `Port` og `Purpose` er `null` for "alle porte" og "alle formål". Dubletkontrollen sammenligner også `null`.
