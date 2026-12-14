# Smtp (service)

**Formål:** sender én mail over SMTP med MailKit.
**Brug det når:** `MailManager` skal sende en mail fra køen eller en testmail.
**Brug det ikke til:** at lægge mails i kø, rendere skabeloner eller gemme forsøg (det er `IMailManager`).
**Eksternt system og konfiguration:** organisationens SMTP-server. Forbindelsen (vært, port, sikkerhed, brugernavn, adgangskode og timeout) kommer pr. kald i `SmtpConnectionDto` fra `MailManager`, som læser tabellen `SmtpConfigurations` og adgangskoden i secret store (`smtp.password`). Mønster: light uden HTTP og uden `SmtpException` (se afvigelserne i projektfilen).

## Metoder
| Metode | Beskrivelse |
|---|---|
| `SendAsync(SmtpConnectionDto connection, OutgoingEmailDto email)` | Kontrollerer værten med `OutboundPolicy.AuthorizeConnectionAsync` (formålet `Smtp`, krypteret svarer til https og ukrypteret til http), forbinder kun til de kontrollerede adresser (`OutboundHttpHandlerFactory.ConnectToAsync`), forhandler TLS efter `Security`, logger ind, hvis der er et brugernavn, og sender tekst- og HTML-udgaven med headerne `Message-ID` og `Auto-Submitted: auto-generated`. Returnerer `SmtpSendResultDto` med udfaldet `Sent`, `TransientFailure` eller `PermanentFailure`, fejlkode, SMTP-statuskode og en redigeret besked. Gentager aldrig selv. |

## Klassifikation (`SmtpErrorClassifier`)
| Fejl | Udfald | Kode |
|---|---|---|
| SMTP 4xx (fx 421, 451) | Midlertidig | `smtp.recipient_rejected`, `smtp.sender_rejected`, `smtp.message_rejected` eller `smtp.unexpected_status` |
| SMTP 5xx (fx 550, 554) | Permanent | samme koder |
| Login afvist | Permanent | `smtp.auth_failed` |
| TLS-forhandling eller certifikat fejler | Permanent | `smtp.tls_failed` |
| Serveren understøtter ikke STARTTLS | Permanent | `smtp.starttls_unsupported` |
| Login uden kryptering | Permanent (intet sendes) | `smtp.insecure_login` |
| Blokeret af reglerne for udgående kald | Permanent | `smtp.blocked` |
| Ugyldig adresse | Permanent | `smtp.invalid_address` |
| DNS, forbindelse, protokol og timeout | Midlertidig | `smtp.dns`, `smtp.connection`, `smtp.protocol`, `smtp.timeout` |
| Ukendte exceptions | Klassificeres ikke | Kastes videre, `MailManager` logger og prøver igen (`mail.internal_error`) |

## Faldgruber
- Certifikat og værtsnavn valideres altid. Der er ingen indstilling, der godtager ugyldige certifikater.
- EHLO sender navnet `keymaster`, ikke maskinens navn.
- Beskeder fra serveren redigeres med `SecretRedactor`, og adgangskoden fjernes, hvis den mod forventning står i teksten.
- En SMTP-server på localhost eller et privat net kræver en tilladt destination med formålet E-mail (SMTP) og porten. Ukrypteret SMTP kræver desuden **Tillad http**.
