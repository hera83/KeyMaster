# KeyController (service)

**Formål:** taler med én services KeyController (templatens `KeysController`): læser nøglelisten og opretter, retter, sletter og ruller nøgler over med servicens Master Key.
**Brug det når:** opgaven skal hente fra eller ændre nøgler på en service. Kald den via en manager (`KeySyncManager`, i step 09 også nøgleadministrationen), som henter Master Key i secret store lige før kaldet.
**Brug det ikke til:** KeyMasters egen kopi af nøglerne (det er `IRemoteKeyRepository`) eller overvågning af REST og MCP (step 10).
**Eksternt system og konfiguration:** alle services, der følger KeyController-standarden. Adressen og Master Key kommer pr. kald i `KeyControllerConnection` fra service-registeret, ikke fra appsettings. Kaldene går gennem den udgående klient `OutboundClients.KeyController` (30 sekunder, højst 1 MB svar, SSRF-reglerne i `outbound.md`). Timeout pr. service: `ServiceEndpoints.TimeoutSeconds` på KeyController-endpointet. Mønster: light med HTTP via `IHttpClientFactory`, uden `<System>Exception` (se Fejl nedenfor). Spec: `swagger.json` (testservicens Keys og Health, Standard v1).

## Metoder
| Metode | Endpoint | Beskrivelse |
|---|---|---|
| `ValidateAsync(connection)` | `GET {url}/GetAll` | Tester forbindelse og Master Key uden at ændre noget. Værdien er antallet af nøgler. |
| `GetSnapshotAsync(connection)` | `GET {url}/GetAll` | Hele listen. Lykkes kun ved 200, et svar, der kan læses helt (højst 1 MB), og gyldige, unikke id'er. |
| `GetKeyAsync(connection, id)` | `GET {url}/GetById/{id}` | Én nøgle. |
| `CreateKeyAsync(connection, request)` | `POST {url}/Create` | Opretter. Svaret har den rå nøgle i `Key` (`KeySecret`). |
| `UpdateKeyAsync(connection, id, request)` | `PUT {url}/Update/{id}` | Overskriver alle felter. |
| `DeleteKeyAsync(connection, id)` | `DELETE {url}/Delete/{id}` | Sletter. 204 ved succes. |
| `RolloverKeyAsync(connection, id)` | `POST {url}/Rollover/{id}` | Ny værdi. Svaret har den nye rå nøgle i `Key`. |

`{url}` er KeyController-URL'en fra registret (fx `https://service/api/Keys`). `OperationUri` lægger operationen til stien og fjerner query og fragment.

## Kontrakt
`KeyControllerContract` beskriver, hvad en kontraktversion kan. Hver service har `ContractVersion` (standard `standard-v1`).

| Funktion (`KeyControllerCapability`) | Standard v1 |
|---|---|
| `ListKeys`, `GetKey`, `CreateKey`, `UpdateKey`, `DeleteKey`, `RolloverKey` | Ja |
| `Permissions` (rettigheder pr. nøgle) | Nej |
| `MasterKeyRotation` (skift af Master Key via API) | Nej, manuel procedure på fanen KeyController |
| `UsageStatistics` | Nej |

## Fejl: klassificerede resultater
Metoderne kaster ikke ved fejl fra servicen. De returnerer `KeyControllerResult`/`KeyControllerResult<T>` med `Outcome`, `StatusCode` (null uden svar), `Message` (dansk og altid redigeret med `SecretRedactor`) og `Duration`.

| Udfald | Hvornår |
|---|---|
| `Success` | 2xx og et svar, der kan læses |
| `BadRequest`, `Unauthorized`, `Forbidden`, `NotFound`, `Conflict`, `TooManyRequests` | 400, 401, 403, 404, 409 og 429 (429 nævner `Retry-After`) |
| `ServerError` | 5xx |
| `UnexpectedStatus` | Andre statuskoder og omdirigeringer (3xx), som KeyMaster ikke følger (`StatusCode` er sat) |
| `Timeout` | Ingen headers eller body inden for timeout |
| `TransportError` | Forbindelsen kunne ikke åbnes eller blev afbrudt |
| `Blocked` | KeyMasters SSRF-regler stoppede kaldet, før det blev sendt |
| `InvalidResponse` | Svaret kunne ikke læses, var for stort, eller nøglelisten havde tomme, manglende eller dublerede id'er |
| `UnknownOutcome` | Kun `Create` og `Rollover`: timeout, afbrudt forbindelse efter afsendelse, en omdirigering, et svar, der ikke kunne læses efter 2xx, og 500, 502 og 504. Handlingen kan være udført, så kaldet gentages aldrig automatisk. |

## Faldgruber
- Master Key står kun i `KeyControllerConnection.MasterKey` (internal) og sendes kun i `x-api-key`. `ToString()` viser kun adressen.
- `KeySecret` (den rå nøgle fra `Create` og `Rollover`) viser `[REDIGERET]` i `ToString()` og kan ikke serialiseres. Kun `Reveal()` giver værdien, og den må kun vises én gang til brugeren.
- Et ufuldstændigt svar må aldrig slette noget lokalt. Brug kun `GetSnapshotAsync`'s værdi, når `IsSuccess` er sand.
- Tidspunkter fra servicen kan komme uden zone. `KeySyncManager` regner dem som UTC (`AsUtc`).
