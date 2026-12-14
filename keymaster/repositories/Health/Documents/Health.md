# Health (repository)

**Formål:** tjekker, om appens database kan nås og er migreret. Bruges af `/Health/Ready`.
**Brug det når:** drift eller overvågning skal vide, om appen er klar til at tage imod trafik.
**Brug det ikke til:** overvågning af de services, KeyMaster administrerer (det er overvågningen).
**Tabeller/filer:** ingen tabel. Åbner en forbindelse til `app.db` og læser migrationshistorikken.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `IsDatabaseReadyAsync()` | `true`, når `app.db` kan åbnes, og der ikke mangler migrationer. |

## Faldgruber
- Repositoriet har ingen `Dtos/` og `Mappers/`, fordi det kun returnerer `bool` (bevidst afvigelse, se projektfilen).
