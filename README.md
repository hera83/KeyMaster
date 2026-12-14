# KeyMaster

KeyMaster er en web-app til at administrere API-nøgler og overvåge de API'er og MCP-servere, der bruger KeyController-standarden. Den samler services, nøgler, forbrugere, overvågning og alarmer ét sted.

## Krav

- .NET SDK 10.0
- `dotnet-ef` til migrationer: `dotnet tool install --global dotnet-ef`

## Build og kørsel

```bash
dotnet build
dotnet run --project keymaster --launch-profile http
```

Appen lytter på `http://localhost:5200` (profilen `https` også på `https://localhost:7200`). Databasen `keymaster/app_dbs/app.db` oprettes og migreres automatisk ved opstart.

Den første administrator oprettes ved første opstart fra `Users:InitialAdmin`, når der ikke findes brugere.

## Konfiguration

Alle indstillinger står i `keymaster/appsettings.json` med tomme værdier. Rigtige værdier sættes i `appsettings.Development.json` (lokalt, ikke i git) eller som miljøvariabler i drift (fx `Users__InitialAdmin__Password`).

| Indstilling | Betydning | Secret |
|---|---|---|
| `ConnectionStrings:Default` | SQLite-databasen, relativt til projektmappen | Nej |
| `Users:InitialAdmin:UserName` | Brugernavn til den første administrator | Nej |
| `Users:InitialAdmin:Password` | Adgangskode til den første administrator | Ja |

## Drift

- `GET /Health/Live` svarer, når processen kører.
- `GET /Health/Ready` svarer 200, når databasen kan nås og er migreret, ellers 503.
- Tag backup af `keymaster/app_dbs/` og `keymaster/app_files/`.

## Licens

Se `LICENSE.txt`.
