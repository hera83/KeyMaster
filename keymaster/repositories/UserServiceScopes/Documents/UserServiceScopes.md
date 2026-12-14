# UserServiceScopes (repository)

**Formål:** hvilke services en bruger uden administratorrollen må se og arbejde med: hele miljøer og/eller enkelte services.
**Brug det når:** adgangen pr. service skal vises eller ændres (siden **Adgang til services** under Brugere), eller når `ServiceAccess` skal bygge brugerens adgang.
**Brug det ikke til:** rollerne (de står på brugeren) eller administratorer, som altid har adgang til alt.
**Tabeller/filer:** `UserServiceScopes` med præcis én af `Environment` og `ServiceId` pr. række (check-constraint). Rækkerne slettes med brugeren eller servicen.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetByUserAsync(Guid userId)` | Brugerens miljøer og services (`UserServiceAccessDto`). Tom, hvis brugeren ingen adgang har. |
| `ReplaceAsync(Guid userId, UserServiceAccessDto access)` | Erstatter hele adgangen i én transaktion. Dubletter fjernes, og ukendte services ignoreres. `false`, hvis brugeren ikke findes. |

## Faldgruber
- Et miljø giver også adgang til services, der registreres i miljøet senere. Enkelte services giver kun adgang til dem.
- Ingen rækker betyder ingen adgang. Det er bevidst, så en ny bruger ikke ser noget, før en administrator giver adgang.
- Ændringen gælder fra brugerens næste request, fordi `ServiceAccess` læser adgangen pr. request.
