# Leases (repository)

**Formål:** navngivne leases, så kun én proces ad gangen udfører et bestemt job, også når flere instanser deler databasen.
**Brug det når:** et job ikke må køre to gange samtidig (synkronisering pr. service, senere overvågning, alarmer og mailkø).
**Brug det ikke til:** låse inden for én request (brug en transaktion).
**Tabeller/filer:** `Leases` med unikt `Name`, `Owner` og `ExpiresAt`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `TryAcquireAsync(string name, string owner, TimeSpan duration)` | Tager leasen atomisk: `true`, hvis den var fri, udløbet eller allerede ejet af `owner` (så forlænges den). `false`, hvis en anden har den. |
| `ReleaseAsync(string name, string owner)` | Slipper leasen, hvis `owner` ejer den. |
| `GetAsync(string name)` | Leasen, eller `null`. |

## Faldgruber
- Tiden kommer fra `TimeProvider`, så testene kan lade en lease udløbe med `FakeTimeProvider`.
- To samtidige forsøg på at oprette samme lease fanges af det unikke indeks (SQLite-fejl 2067) og giver `false`.
- Brug et nyt `owner` (fx et Guid) pr. kørsel, og slip leasen i `finally`. Vælg en varighed, der er længere end jobbet kan tage.
- Navne: `keysync:{serviceId}` (step 08). Nye jobs vælger et præfiks og skriver det her.
