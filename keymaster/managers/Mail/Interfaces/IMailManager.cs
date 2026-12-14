using keymaster.Data.Models;
using keymaster.Managers.Mail.Dtos;
using keymaster.Repositories.EmailTemplates.Dtos;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Mail.Interfaces;

public interface IMailManager
{
    /// <summary>SMTP-indstillingerne uden adgangskode.</summary>
    Task<SmtpSettingsDto> GetSettingsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Validerer og gemmer SMTP-indstillingerne. Adgangskoden gemmes kun i secret store og kun, når NewPassword er sat.
    /// Skriver smtp.settings_changed i revisionsloggen (aldrig adgangskoden).
    /// </summary>
    Task<MailActionResultDto> SaveSettingsAsync(SaveSmtpSettingsDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default);

    Task<List<EmailTemplateDto>> GetTemplatesAsync(CancellationToken cancellationToken = default);

    Task<EmailTemplateDto?> GetTemplateAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Validerer variablerne og gemmer en ny version af skabelonen. Skriver email_template.updated i revisionsloggen.</summary>
    Task<MailActionResultDto> UpdateTemplateAsync(Guid id, UpdateEmailTemplateDto dto, Guid expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>Renderer emne og indhold med eksempeldata. Fejl i variablerne står i Errors.</summary>
    (RenderedEmailDto Preview, List<(string Field, string Message)> Errors) Preview(EmailTemplateType type, string? subject, string? body);

    /// <summary>
    /// Renderer den aktuelle skabelon og lægger én mail pr. gyldig modtager i kø. Bruges af notifikationerne (step 14).
    /// Kræver ikke, at SMTP er sat op: mailene venter i køen.
    /// </summary>
    Task<EnqueueMailResultDto> EnqueueAsync(EnqueueMailDto dto, CancellationToken cancellationToken = default);

    /// <summary>Mailkøen (venter, sendes, genforsøg og opgivet) eller historikken med antal pr. tilstand, kun for services med adgang.</summary>
    Task<MailQueueListDto> SearchAsync(ServiceAccessDto access, SearchNotificationJobsDto search, CancellationToken cancellationToken = default);

    Task<NotificationJobDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<NotificationJobDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Sender en mail igen fra start (Genforsøg, Opgivet eller Fejlet). Skriver mail.retried i revisionsloggen.</summary>
    Task<MailActionResultDto> RetryAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Annullerer en mail, der venter. Skriver mail.cancelled med begrundelsen i revisionsloggen.</summary>
    Task<MailActionResultDto> CancelAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    /// <summary>Sender en testmail med det samme med ét forsøg og ingen genforsøg. Skriver mail.test_sent i revisionsloggen.</summary>
    Task<TestMailResultDto> SendTestAsync(string recipient, string actor, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ét gennemløb af mailkøen: claimer forfaldne mails med lease (owner), kontrollerer dem igen lige før afsendelsen, sender
    /// dem og gemmer forsøget. Midlertidige fejl prøves igen efter MailBackoff, permanente fejl og 5 forsøg giver Opgivet.
    /// Gør intet, når SMTP ikke er sat op.
    /// </summary>
    Task<MailProcessResultDto> ProcessDueAsync(string owner, CancellationToken cancellationToken = default);
}
