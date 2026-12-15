# KeyMaster

KeyMaster er en web-app til at administrere API-nøgler og overvåge de API'er og MCP-servere, der bruger KeyController-standarden. Har du mange services, der hver især udsteder deres egne API-nøgler, samler KeyMaster dem ét sted: hvem har en nøgle til hvad, hvornår udløber den, og svarer servicerne, som de skal?

## Hvad er KeyController-standarden?

En service, der følger standarden, administrerer selv sine API-nøgler under `/api/Keys` med actionerne `GetAll`, `GetById`, `Create`, `Update`, `Delete` og `Rollover`. Endpoints er beskyttet af servicens **Master Key**. Klienterne kalder servicen med deres egen nøgle i headeren `x-api-key`, og servicen kontrollerer den selv.

KeyMaster bruger servicens Master Key til at oprette, forny og tilbagekalde nøgler på servicen og til at holde en kopi af nøglernes oplysninger (aldrig selve nøglerne). Den overvåger samtidig servicens REST-API, MCP-server og certifikat.

```mermaid
flowchart LR
    Brugere[Administratorer og drift] -->|https| Proxy[Reverse proxy]
    Proxy -->|http, port 8080| KM[KeyMaster]
    KM -->|Master Key: /api/Keys| S[API- og MCP-services]
    KM -->|overvågning: health, REST, MCP og TLS| S
    KM -->|SMTP| Mail[Mailserver]
    Klienter[Klienter og AI-agenter] -->|x-api-key| S
```

**KeyMaster ligger ikke i request-stien.** Servicerne kontrollerer selv nøglerne, så klienterne virker, også når KeyMaster er stoppet.

## Funktioner

- **Services:** registrér en service med KeyController-, REST-, MCP- og OpenAPI-adresse. Master Key og overvågningsnøglen gemmes krypteret (AES-256-GCM).
- **API-nøgler og forbrugere:** opret, ret, forny, deaktivér, rotér og tilbagekald nøgler på servicen. En ny nøgle vises kun én gang. KeyMaster gemmer kun en forhåndsvisning.
- **Overvågning:** KeyController, REST health, en REST-test, TLS-certifikatet og MCP (protokol, tool-katalog med ændringer og godkendte read-only tool-tests), hver med sin egen status og historik.
- **Alarmer:** hændelser med eskalering, kvittering og vedligeholdelsesvinduer.
- **Mails:** påmindelser om nøgler, der udløber, mails om hændelser og en mailkø med genforsøg over SMTP. Skabelonerne kan rettes.
- **Dashboard, søgning, dokumentation** (servicernes OpenAPI og MCP-katalog) og **revisionslog** med CSV-eksport.
- **Sikkerhed:** roller (Administrator, API-administrator, Drift og Læseadgang) og adgang pr. service, totrinsbekræftelse (TOTP), genbekræftelse af kritiske handlinger, beskyttelse mod SSRF på alle udgående kald, redigering af hemmeligheder i logs og en Content-Security-Policy uden inline-scripts.

## Installation med Docker

KeyMaster kører som én container med http på port 8080. https afsluttes af en reverse proxy foran, fx Caddy, nginx, Traefik eller en load balancer. Data ligger i to Docker-volumes, og hemmelighederne står i filen `.env`.

### Krav

- Docker Engine med Compose v2 (`docker compose version`). Image'et bygges til den arkitektur, serveren har (amd64 eller arm64).
- Et værtsnavn (fx `keymaster.firma.dk`) og en reverse proxy med et certifikat. **https er påkrævet:** login-cookien sendes kun over https, så login virker ikke over almindelig http.
- En authenticator-app på telefonen til totrinsbekræftelse (fx Microsoft Authenticator, Google Authenticator eller en password manager med koder).

### 1. Hent koden

```bash
git clone https://github.com/hera83/KeyMaster.git
cd KeyMaster
```

### 2. Lav `.env`

```bash
cp .env.example .env
chmod 600 .env
openssl rand -base64 32
```

Åbn `.env`, og udfyld mindst:

| Nøgle | Værdi |
|---|---|
| `SecretStore__EncryptionKey` | Nøglen fra `openssl rand -base64 32` (44 tegn) |
| `Users__InitialAdmin__UserName` | Brugernavnet på den første administrator, fx `admin` |
| `Users__InitialAdmin__Password` | En adgangskode på mindst 12 tegn |
| `KeyMaster__BaseUrl` | Adressen, brugerne åbner, fx `https://keymaster.firma.dk`. Bruges til links i mails. |

> **Gem krypteringsnøglen et sikkert sted uden for serveren**, fx i en password manager. Den krypterer alle Master Keys og andre hemmeligheder i databasen. Uden den kan de ikke læses efter en gendannelse, og den må aldrig ligge sammen med databasens backup.

Står der `$` eller `#` i en værdi, så sæt den i enkelte anførselstegn: `Users__InitialAdmin__Password='…'`.

### 3. Start KeyMaster

```bash
docker compose up -d --build
docker compose ps
```

Første gang tager det et par minutter at bygge image'et. Databasen oprettes og migreres automatisk. Efter op til et minut viser `docker compose ps` containeren som `healthy`. Følg loggen med `docker compose logs -f keymaster`.

Fejler opstarten, står årsagen i loggen. En manglende eller ugyldig krypteringsnøgle stopper KeyMaster med det samme og med navnet på indstillingen.

### 4. Sæt reverse proxyen op

Proxyen sender trafikken videre til KeyMaster på port 8080 og fortæller i headerne `X-Forwarded-For` og `X-Forwarded-Proto`, hvem klienten er, og at forbindelsen var https. KeyMaster bruger kun headerne fra de net og adresser, der står i `ReverseProxy__KnownNetworks` og `ReverseProxy__KnownProxies`. Standarden i `.env.example` er `172.16.0.0/12`, som dækker Dockers egne net.

**Caddy på samme maskine** (henter selv et certifikat fra Let's Encrypt og sender headerne af sig selv):

```caddyfile
keymaster.firma.dk {
    reverse_proxy 127.0.0.1:8080
}
```

**nginx på samme maskine:**

```nginx
server {
    listen 443 ssl;
    server_name keymaster.firma.dk;
    ssl_certificate     /etc/ssl/keymaster/fullchain.pem;
    ssl_certificate_key /etc/ssl/keymaster/privkey.pem;

    location / {
        proxy_pass http://127.0.0.1:8080;
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

**Proxyen kører selv i en container:** forbind den til KeyMasters net, og send til `http://keymaster:8080`. Så går trafikken ikke over port 8080 på værten.

```bash
docker network connect keymaster_default <proxy-container>
```

Kommandoen skal køres igen, hvis KeyMasters net laves på ny (efter `docker compose down`). Har proxyen sin egen compose-fil, kan nettet i stedet stå der som et `external`-net med navnet `keymaster_default`.

Docker giver normalt sine net adresser i `172.16.0.0/12`, men med mange net kan det blive `192.168.x.x`. Se nettets adresse med `docker network inspect keymaster_default`, og tilføj det i `ReverseProxy__KnownNetworks`, hvis det ligger uden for. Får alle brugere **For mange forsøg** på én gang, så stoler KeyMaster ikke på proxyen og ser alle med proxyens adresse.

**Proxyen står på en anden maskine** (fx en load balancer): sæt `KEYMASTER_BIND_ADDRESS=0.0.0.0` og `ReverseProxy__KnownProxies` til proxyens IP-adresse i `.env`, og kør `docker compose up -d`. Luk port 8080 for alle andre end proxyen. Bemærk, at Docker åbner udstillede porte uden om værtens egen firewall (fx ufw), så brug en firewall foran serveren eller kæden `DOCKER-USER`.

Som standard udstilles port 8080 kun på `127.0.0.1` (`KEYMASTER_BIND_ADDRESS` i `.env`), så kun en proxy på samme maskine kan nå KeyMaster direkte.

### 5. Første login

1. Åbn `https://keymaster.firma.dk`, og log ind med den første administrator.
2. Tilmeld totrinsbekræftelse: scan QR-koden med authenticator-appen, skriv koden, og gem gendannelseskoderne et sikkert sted.
3. Fjern `Users__InitialAdmin__Password` fra `.env`, og kør `docker compose up -d`. Den bruges kun, når der ikke findes brugere.
4. Opret mindst én administrator mere under **Administration → Brugere og roller**, så I ikke står uden adgang, hvis en telefon bliver væk.
5. Sæt SMTP op under **Administration → E-mail (SMTP)**, og send en testmail.
6. Ligger jeres services på et internt net (fx `10.x` eller `192.168.x`), så tilføj dem under **Administration → Tilladte destinationer**. KeyMaster kalder kun offentlige https-adresser uden videre.
7. Registrér den første service under **Services**.

## Drift i Docker

### Ændre indstillinger

Ret `.env`, og kør `docker compose up -d`. Containeren laves på ny med de nye værdier. Mange indstillinger (tidszone, intervaller, opbevaringstider, krav om totrinsbekræftelse) ændres i stedet under **Administration** uden genstart.

### Data og backup

| Volume | Indhold |
|---|---|
| `keymaster_app_dbs` | `app.db` (alle data, også de krypterede hemmeligheder), `log.db` (teknisk log) og `dataprotection-keys/` (nøglerne til login-cookierne) |
| `keymaster_app_files` | Filer, KeyMaster gemmer |

Tag backup med KeyMaster stoppet i et par sekunder, så databasen er hel. Servicerne og deres klienter mærker intet, fordi KeyMaster ikke ligger i request-stien.

```bash
mkdir -p backup
docker compose stop keymaster
docker run --rm -v keymaster_app_dbs:/data:ro -v "$PWD/backup":/backup alpine \
    tar czf /backup/keymaster_app_dbs-$(date +%F).tar.gz -C /data .
docker run --rm -v keymaster_app_files:/data:ro -v "$PWD/backup":/backup alpine \
    tar czf /backup/keymaster_app_files-$(date +%F).tar.gz -C /data .
docker compose start keymaster
```

Flyt backupperne væk fra serveren. Krypteringsnøglen (`.env`) gemmes for sig og aldrig sammen med backupperne.

**Gendannelse** (kræver den krypteringsnøgle, der gjaldt, da backuppen blev taget):

```bash
docker compose down
docker run --rm -v keymaster_app_dbs:/data -v "$PWD/backup":/backup alpine \
    sh -c 'find /data -mindepth 1 -delete && tar xzf /backup/keymaster_app_dbs-<dato>.tar.gz -C /data'
docker run --rm -v keymaster_app_files:/data -v "$PWD/backup":/backup alpine \
    sh -c 'find /data -mindepth 1 -delete && tar xzf /backup/keymaster_app_files-<dato>.tar.gz -C /data'
docker compose up -d
```

Log ind bagefter, og tjek under **Administration → Sikkerhed**, at ingen hemmeligheder står som **Ikke indlæst**. Øver I gendannelsen på en anden maskine, så sæt `Workers__Enabled=false` i dens `.env`, så den ikke måler servicerne og sender mails en gang til.

`docker compose down` sletter ikke volumes. Brug aldrig `docker compose down -v`, medmindre data skal slettes.

### Opdatering

```bash
# 1. Backup (ovenfor), og gem det nuværende image til en evt. tilbageførsel
docker tag keymaster:latest keymaster:forrige

# 2. Hent og start den nye version
git pull
docker compose up -d --build
docker compose ps
```

Databasen migreres automatisk ved første start. Læs ændringerne i git-loggen for nye indstillinger i `.env.example`.

**Tilbageførsel:** migrationer køres ikke baglæns, så den forrige version skal have backuppen fra før opdateringen:

```bash
docker compose down
# gendan backuppen (ovenfor, uden den sidste linje)
docker tag keymaster:forrige keymaster:latest
docker compose up -d --no-build
```

### Overvågning af KeyMaster selv

| Endpoint | Svarer 200, når |
|---|---|
| `GET /Health/Live` | Processen svarer. |
| `GET /Health/Ready` | Databasen svarer og overvågningen kører. Bruges af containerens healthcheck. |
| `GET /Health/Worker` | Overvågningen har kørt inden for 90 sekunder (ellers 503). |

Endpointsene kræver ikke login. KeyMaster melder selv **Overvågningen kører ikke** som hændelse, men kan ikke sende en alarm, når hele serveren er nede. Lad derfor et andet system kalde `https://keymaster.firma.dk/Health/Ready` hvert minut.

Containeren kører i dansk tid (`TZ=Europe/Copenhagen`), så tidsstemplerne i `docker compose logs` er danske. KeyMaster gemmer alle tidspunkter i UTC og viser dem i tidszonen fra **Administration → Generelt**.

### Skifte krypteringsnøglen

1. Generér en ny nøgle med `openssl rand -base64 32`.
2. Flyt den gamle nøgle til `SecretStore__PreviousEncryptionKeys`, sæt den nye i `SecretStore__EncryptionKey`, og kør `docker compose up -d`.
3. Klik **Genkryptér hemmeligheder** under **Administration → Sikkerhed**.
4. Når siden viser 0 hemmeligheder med den gamle nøgle, så tøm `SecretStore__PreviousEncryptionKeys`, og kør `docker compose up -d`. Alle brugere skal logge ind igen.

### Nødadgang

Har den eneste administrator mistet både telefonen og gendannelseskoderne, så sæt `Security__EmergencyMfaReset__UserName` og en lang, tilfældig `Security__EmergencyMfaReset__Code` i `.env`, og kør `docker compose up -d`. Administratorens totrinsbekræftelse nulstilles ved opstarten. Fjern begge værdier igen bagefter.

## Konfiguration

Alle indstillinger står i `keymaster/appsettings.json` med tomme eller ufarlige standardværdier. I Docker sættes de i `.env` med `__` i stedet for `:`, fx `SecretStore__EncryptionKey`. De vigtigste:

| Indstilling | Betydning | Secret |
|---|---|---|
| `SecretStore:EncryptionKey` | Krypteringsnøglen til hemmeligheder og login-cookiernes nøgler. Påkrævet. Gem den adskilt fra databasen. | Ja |
| `SecretStore:PreviousEncryptionKeys` | Tidligere nøgler, mens krypteringsnøglen skiftes | Ja |
| `Users:InitialAdmin:UserName` og `:Password` | Den første administrator. Adgangskoden kan fjernes bagefter. | `Password` |
| `KeyMaster:BaseUrl` | KeyMasters egen adresse til links i mails | Nej |
| `ReverseProxy:KnownNetworks` og `:KnownProxies` | Net og adresser, KeyMaster tager imod `X-Forwarded-For` og `X-Forwarded-Proto` fra | Nej |
| `Security:EmergencyMfaReset:UserName` og `:Code` | Nødadgang (ovenfor). Tom til hverdag. | `Code` |
| `Workers:Enabled` | `false` slår baggrundsjob fra i denne instans | Nej |
| `ConnectionStrings:Default` | SQLite-databasen, relativt til programmappen | Nej |

SMTP sættes op under **Administration → E-mail (SMTP)** og ikke i konfigurationen. Adgangskoden gemmes krypteret.

## Udvikling uden Docker

Krav: .NET SDK 10.0 og til nye migrationer `dotnet-ef` (`dotnet tool install --global dotnet-ef`).

```bash
dotnet build
dotnet run --project keymaster --launch-profile http
```

Appen lytter på `http://localhost:5200` (profilen `https` også på `https://localhost:7200`). Databasen `keymaster/app_dbs/app.db` oprettes og migreres automatisk.

Lokalt skal `keymaster/appsettings.Development.json` (ikke i git) mindst have:

```json
{
  "SecretStore": { "EncryptionKey": "<32 tilfældige bytes i base64>" },
  "Users": { "InitialAdmin": { "UserName": "admin", "Password": "<mindst 12 tegn>" } }
}
```

Generér krypteringsnøglen med `openssl rand -base64 32` eller i PowerShell med `$b = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b)`.

## Drift uden Docker

KeyMaster kan også køre i IIS (Hosting Bundle 10.0, app-poolen med **AlwaysRunning**) eller som Windows-tjeneste: byg med `dotnet publish keymaster -c Release -o <mappe>`, og opret tjenesten med `sc.exe create KeyMaster binPath= "<mappe>\keymaster.exe --urls https://+:443"`. Konfigurationen sættes som miljøvariabler, og `app_dbs/` og `app_files/` ligger i programmappen. Servér altid over https.

## Licens

Se `LICENSE.txt`.
