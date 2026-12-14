# SystemSettings (repository)

**Formål:** de systemindstillinger, en administrator har ændret under Administration (Generelt og Sikkerhed), og interne markører (fx at en nødnulstilling af totrin er brugt).
**Brug det når:** en indstilling skal gemmes. Læs indstillinger gennem `SystemSettingsProvider` (cachet, med standarderne fra appsettings), ikke direkte her.
**Brug det ikke til:** secrets (de ligger i secret store) eller indstillinger pr. service (de ligger på servicen og kontrollerne).
**Tabeller/filer:** `SystemSettings` (unik `Key`)

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAllAsync()` | Alle gemte indstillinger sorteret efter nøgle. |
| `GetAsync(string key)` | Én indstilling, eller `null`, hvis den ikke er gemt. |
| `SaveAsync(IReadOnlyDictionary<string, string?> values)` | Opretter, retter eller (med `null`) sletter rækkerne i én transaktion. Returnerer antallet af ændrede rækker. |

## Faldgruber
- En indstilling uden række følger standarden fra appsettings. `SettingsManager` sletter derfor rækken, når en værdi gemmes, der er lig standarden.
- Kald `SystemSettingsProvider.ReloadAsync()` efter en ændring, ellers slår den først igennem, når cachen udløber (30 sekunder).
