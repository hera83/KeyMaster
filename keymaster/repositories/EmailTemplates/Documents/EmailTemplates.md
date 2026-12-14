# EmailTemplates (repository)

**Formål:** e-mailskabelonerne: emne og indhold som ren tekst med `{{variabler}}` og en version, der tælles op ved hver ændring.
**Brug det når:** opgaven skal vise, rette eller bruge en skabelon.
**Brug det ikke til:** rendering og validering af variabler (det er `EmailRenderer` og `EmailTemplateCatalog` i `managers/Mail/`).
**Tabeller/filer:** `EmailTemplates`. Én række pr. `EmailTemplateType` (unikt indeks), oprettet af `EmailTemplateSeeder` med faste id'er.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle skabeloner i rækkefølgen af `EmailTemplateType`. |
| `GetByIdAsync(Guid id)` | Én skabelon, eller `null`. |
| `GetByTypeAsync(EmailTemplateType type)` | Skabelonen for typen, eller `null`. Bruges, når en mail lægges i kø. |
| `UpdateAsync(Guid id, UpdateEmailTemplateDto dto, Guid expectedStamp)` | Retter emne og indhold, tæller `Version` op og skifter `ConcurrencyStamp`. `NotFound` eller `Concurrency`. |

## Faldgruber
- Skabeloner oprettes og slettes ikke her. Seederen opretter de manglende ved opstart og ændrer aldrig eksisterende.
- Valider altid variablerne med `EmailRenderer.Validate` før `UpdateAsync`. Repositoriet kontrollerer kun længderne via kolonnerne.
