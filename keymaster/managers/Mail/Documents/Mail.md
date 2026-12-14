# Mail (manager)

**Formål:** KeyMasters e-mail: SMTP-indstillingerne med adgangskoden i secret store, skabelonerne, mailkøen (læg i kø, send med lease, genforsøg og opgivet), testmail og visning af køen. Skriver selv i revisionsloggen.
**Brug det når:** opgaven skal sende en mail fra KeyMaster (notifikationer om hændelser og nøgler), ændre SMTP eller skabeloner, eller vise og behandle mailkøen.
**Brug det ikke til:** selve SMTP-samtalen (det er `ISmtpService`) eller afgørelsen af, hvem der skal have en mail (det er notifikationsreglerne i step 14).
**Bruger:** `ISmtpConfigurationRepository`, `IEmailTemplateRepository`, `INotificationJobRepository`, `ISecretRepository`, `IServiceRepository`, `ISmtpService`, `IAuditTrail`, `MailSettings`, `DisplayTimeZone`, `TimeProvider`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetSettingsAsync()` | SMTP-indstillingerne uden adgangskode (`HasPassword` siger, om der er en). |
| `SaveSettingsAsync(SaveSmtpSettingsDto dto, Guid? expectedStamp)` | Normaliserer og validerer (vært, port, sikkerhed, login kun med kryptering, brugernavn og adgangskode hører sammen, afsender) og gemmer med concurrency-stempel. Ny adgangskode: ny hemmelighed før gem (slettes igen ved konflikt) eller `ReplaceAsync` på den gamle. Uden brugernavn eller med Fjern slettes hemmeligheden. `Invalid` (med feltet), `Concurrency` eller `Success`. Skriver `smtp.settings_changed` med ændringerne og "Adgangskoden: ændret/tilføjet/fjernet", aldrig værdien. |
| `GetTemplatesAsync()` / `GetTemplateAsync(Guid id)` | Skabelonerne (én pr. `EmailTemplateType`). |
| `UpdateTemplateAsync(Guid id, UpdateEmailTemplateDto dto, Guid expectedStamp)` | Trimmer, normaliserer linjeskift, validerer variablerne (`EmailRenderer.Validate`) og gemmer en ny version. `Invalid`, `NotFound`, `Concurrency` eller `Success`. Skriver `email_template.updated`. |
| `Preview(EmailTemplateType type, string? subject, string? body)` | Renderer med eksempeldata fra `EmailTemplateCatalog` uden at gemme. Fejl i variablerne står i `Errors`. |
| `EnqueueAsync(EnqueueMailDto dto)` | Renderer den aktuelle skabelon med værdierne (+ `appName` og `link` ud fra `KeyMaster:BaseUrl`) og lægger én mail pr. gyldig modtager i kø med højst 5 forsøg. `DedupKey` gøres unik pr. modtager (`RecipientDedupKey`), så samme notifikation ikke lægges i kø to gange (`Duplicates`). Ugyldige adresser står i `Invalid`. Modtagere, der allerede har mailen, springes over, før skabelonen renderes. Kræver ikke, at SMTP er sat op. Logikken ligger i den statiske `MailComposer`, som `NotificationManager` også bruger. |
| `SearchAsync(ServiceAccessDto access, SearchNotificationJobsDto search)` | Mailkøen eller historikken med antal pr. tilstand, kun mails for services med adgang og mails uden service. |
| `GetByIdAsync(Guid id)` / `GetDetailsAsync(Guid id)` | Én mail, med indhold og forsøg. |
| `RetryAsync(Guid id)` | Genforsøg, Opgivet og Fejlet sendes igen fra start. Skriver `mail.retried`. |
| `CancelAsync(Guid id, string reason)` | Annullerer en mail, der venter. Kræver en begrundelse. Skriver `mail.cancelled`. |
| `SendTestAsync(string recipient, string actor)` | Sender med det samme med ét forsøg og uden genforsøg (jobbet oprettes claimet af `test:{guid}`). Resultatet står i mailkøen. Skriver `mail.test_sent` med udfaldet. |
| `ProcessDueAsync(string owner)` | Ét gennemløb af køen: annullerer først påmindelser om nøgler, der er ændret eller ikke længere kan få påmindelser (`Superseded`), og claimer højst `Mail:BatchSize` forfaldne mails med lease (2 minutter), kontrollerer leasen igen lige før afsendelsen og sender. Sendt, Genforsøg (`MailBackoff`: 1, 5, 30 og 120 minutter + op til 20 % jitter) eller Opgivet (permanent fejl eller 5 forsøg). `NotConfigured`, når SMTP ikke er sat op, eller adgangskoden ikke kan hentes. |
| `RecipientDedupKey(string dedupKey, string recipient)` | Nøglen + de første 16 hex-tegn af SHA-256 af modtageren (trimmet, små bogstaver). |
| `MessageIdFor(job, senderAddress)` | Jobbets faste Message-ID (`{id}@{afsenderens domæne}`), så et genforsøg har samme Message-ID. |

## Hjælpeklasser
- `EmailTemplateCatalog`: variablerne pr. skabelontype med betydning og eksempel.
- `EmailRenderer`: `{{variabel}}` udskiftes i ren tekst. Ukendte variabler kan ikke gemmes, en variabel uden værdi bliver "–". HTML-udgaven laves ud fra teksten (HTML-encoded, tomme linjer giver afsnit, http(s)-adresser bliver links). Emnet renses for linjeskift og kontroltegn.
- `MailBackoff`: ventetiden før næste forsøg.

## Faldgruber
- Levering garanteres ikke. Går en instans ned midt i en afsendelse, claimes mailen igen, når leasen udløber, og kan komme to gange (samme Message-ID).
- Adgangskoden hentes med `RevealAsync` lige før afsendelsen og står aldrig i en Dto, en besked, en log eller revisionsloggen. Skriv "Adgangskoden: …" og ikke "Adgangskode: …" i revisionsloggen, ellers skjuler `SecretRedactor` linjen.
- Mailen renderes, når den lægges i kø. En ændret skabelon påvirker kun nye mails.
- Mails om hændelser uden service (fx Overvågningen kører ikke) har intet `ServiceId` og vises for alle med adgang til mailkøen.
