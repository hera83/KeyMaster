# KeyMaster

KeyMaster er en web-app til at administrere API-nøgler og overvåge de API'er og MCP-servere, der bruger KeyController-standarden (`/api/Keys` med `GetAll`, `GetById`, `Create`, `Update`, `Delete` og `Rollover`). Den samler services, nøgler, forbrugere, overvågning, alarmer og mails ét sted.

- **Services:** registrér en service med KeyController-, REST-, MCP- og OpenAPI-adresse. Master Key og overvågningsnøglen gemmes krypteret.
- **API-nøgler og forbrugere:** opret, ret, forny, deaktivér, rotér og tilbagekald nøgler på servicen. En ny nøgle vises kun én gang. KeyMaster gemmer kun en forhåndsvisning.
- **Overvågning:** KeyController, REST health, en REST-test, TLS-certifikatet og MCP (protokol, tool-katalog med ændringer og godkendte read-only tool-tests), hver med sin egen status.
- **Alarmer og mails:** hændelser med eskalering og vedligeholdelsesvinduer, påmindelser om nøgler, der udløber, og en mailkø med genforsøg over SMTP.
- **Dashboard, søgning, dokumentation og revisionslog** med CSV-eksport.
- **Sikkerhed:** roller (Administrator, API-administrator, Drift og Læseadgang) og adgang pr. service, totrinsbekræftelse (TOTP), genbekræftelse af kritiske handlinger, beskyttelse mod SSRF på alle udgående kald, redigering af hemmeligheder i logs og en Content-Security-Policy uden inline-scripts.

KeyMaster ligger ikke i request-stien: services validerer selv deres nøgler, så klienterne virker, også når KeyMaster er stoppet.

## Krav

- .NET SDK 10.0 til at bygge (ASP.NET Core Runtime 10.0 til at køre, til IIS Hosting Bundle 10.0)
- `dotnet-ef` til nye migrationer: `dotnet tool install --global dotnet-ef`

## Build og kørsel

```bash
dotnet build
dotnet run --project keymaster --launch-profile http
```

Appen lytter på `http://localhost:5200` (profilen `https` også på `https://localhost:7200`). Databasen `keymaster/app_dbs/app.db` oprettes og migreres automatisk ved opstart.

Lokalt skal `keymaster/appsettings.Development.json` (ikke i git) mindst have:

```json
{
  "SecretStore": { "EncryptionKey": "<32 tilfældige bytes i base64>" },
  "Users": { "InitialAdmin": { "UserName": "admin", "Password": "<mindst 12 tegn>" } }
}
```

Generér krypteringsnøglen med `openssl rand -base64 32` eller i PowerShell med `$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)`. Den første administrator oprettes ved første opstart, når der ikke findes brugere, og skal tilmelde sig totrinsbekræftelse med en authenticator-app ved første login.

## Konfiguration

Alle indstillinger står i `keymaster/appsettings.json` med tomme eller ufarlige standardværdier. I drift sættes de som miljøvariabler med `__` som separator, fx `SecretStore__EncryptionKey`. Mange af dem kan en administrator også ændre under **Administration** uden genstart. SMTP sættes op under **Administration → E-mail (SMTP)** og ikke i konfigurationen.

| Indstilling | Betydning | Secret |
|---|---|---|
| `SecretStore:EncryptionKey` | Krypteringsnøglen til hemmeligheder og login-cookiernes nøgler. Påkrævet. Gem den adskilt fra databasen. | Ja |
| `SecretStore:PreviousEncryptionKeys` | Tidligere nøgler, mens krypteringsnøglen skiftes | Ja |
| `Users:InitialAdmin:UserName` og `:Password` | Den første administrator. Adgangskoden kan fjernes bagefter. | `Password` |
| `KeyMaster:BaseUrl` | KeyMasters egen adresse til links i mails | Nej |
| `Workers:Enabled` | `false` slår baggrundsjob fra i denne instans (fx en ren web-instans ved siden af en instans med baggrundsjob) | Nej |
| `ConnectionStrings:Default` | SQLite-databasen, relativt til programmappen | Nej |

## Drift

- Kør KeyMaster i IIS (Hosting Bundle, app-poolen med **AlwaysRunning**) eller som Windows-tjeneste: `sc.exe create KeyMaster binPath= "<mappe>\keymaster.exe --urls https://+:443"`. Servér altid over https, fordi login-cookien kræver det.
- Byg til drift med `dotnet publish keymaster -c Release -o <mappe>`.
- `GET /Health/Live` (processen svarer), `GET /Health/Ready` (databasen og, med baggrundsjob, overvågningen) og `GET /Health/Worker` (overvågningen kører på en instans) kræver ikke login. Lad et andet system kalde `/Health/Ready`, så du får en alarm, hvis KeyMaster er nede.
- **Backup:** `app_dbs/app.db` (med `sqlite3 app.db ".backup '<fil>'"`, mens appen kører, eller hele `app_dbs/` med appen stoppet), `app_dbs/dataprotection-keys/` og `app_files/`. Gem `SecretStore:EncryptionKey` for sig: uden den kan hemmelighederne ikke læses efter en gendannelse.
- **Opdatering:** tag en backup, stop appen, kopiér den nye version over programmappen uden at slette `app_dbs/` og `app_files/`, og start igen. Databasen migreres automatisk. Migrationer køres ikke baglæns, så en tilbageførsel er den forrige version plus backuppen.

## Licens

Se `LICENSE.txt`.
