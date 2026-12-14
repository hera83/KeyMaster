# SmtpConfigurations (repository)

**Formål:** KeyMasters SMTP-forbindelse: vært, port, kryptering, brugernavn, afsender og id'et på adgangskoden i secret store.
**Brug det når:** opgaven skal læse eller gemme SMTP-indstillingerne.
**Brug det ikke til:** adgangskoden (den ligger i `Secrets` med formålet `smtp.password` og læses med `ISecretRepository`) eller afsendelse (det er `ISmtpService`).
**Tabeller/filer:** `SmtpConfigurations`. Der er højst én række med id'et `SmtpConfigurationConfiguration.SingletonId`.

## Metoder
| Metode | Beskrivelse |
|---|---|
| `GetAsync()` | Rækken, eller `null`, når SMTP aldrig er sat op. `IsConfigured` er sand, når vært og afsender er udfyldt. |
| `SaveAsync(SaveSmtpConfigurationDto dto, Guid? expectedStamp)` | Opretter eller retter rækken. `Concurrency`, når `ConcurrencyStamp` er ændret, eller når rækken blev oprettet af en anden samtidig. |

## Faldgruber
- Adgangskoden står aldrig her. `MailManager` gemmer den i secret store og sætter kun `PasswordSecretId`.
- Ret aldrig rækken uden `expectedStamp`: to administratorer, der gemmer samtidig, skal få en konflikt.
