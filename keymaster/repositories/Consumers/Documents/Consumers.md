# Consumers (repository)

**Formål:** Forbrugerne af nøgler: systemer, integrationer, personer og AI-agenter, der bruger nøgler på en eller flere services.
**Brug det når:** opgaven handler om forbrugere (oprette, rette, slette, liste med antal nøgler).
**Brug det ikke til:** nøglerne selv (`RemoteKeys` er kopien fra servicerne, `KeyMetadataEntries` er KeyMasters egne oplysninger om nøglen).
**Tabeller/filer:** `Consumers`

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SearchAsync(ServiceAccessDto access)` | Alle forbrugere sorteret efter navn med antal services og nøgler. Tæller kun nøgler, der findes, på services, brugeren har adgang til, og som ikke er arkiveret. |
| `GetAllAsync()` | Alle forbrugere sorteret efter navn (valglister). |
| `GetByIdAsync(Guid id)` | Én forbruger, eller `null`. |
| `CreateAsync(SaveConsumerDto dto)` | Opretter. `DuplicateName`, hvis navnet findes (uden forskel på store og små bogstaver). |
| `UpdateAsync(Guid id, SaveConsumerDto dto)` | Retter. `NotFound` eller `DuplicateName`. |
| `DeleteAsync(Guid id)` | Sletter forbrugeren i en transaktion. Nøglerne beholdes og mister kun koblingen. `true`, hvis den fandtes. |

## Faldgruber
- Navnet har collation `NOCASE` og et unikt indeks. To samtidige oprettelser med samme navn giver `DuplicateName` for den sidste (SQLite-fejl 2067).
- Forbrugere er ikke knyttet til én service. Adgang pr. service gælder kun tællingen og nøglerne, ikke selve forbrugeren.
