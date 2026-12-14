using keymaster.Data.Models;
using keymaster.Managers.Notifications.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Notifications.Interfaces;

/// <summary>
/// Notifikationerne: mailreglerne for nøgler (global, service og nøgle), påmindelser om udløb og mails ud fra outboxen
/// (hændelser og nøglehændelser). Mails lægges i kø med MailComposer og sendes af mailkøen.
/// </summary>
public interface INotificationManager
{
    /// <summary>Den globale regel og de services og nøgler, brugeren har adgang til, der har deres egen.</summary>
    Task<NotificationRulesOverviewDto> GetOverviewAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    /// <summary>Reglen for den globale regel (scopeId null), en service eller en nøgle, eller null, hvis servicen eller nøglen ikke findes.</summary>
    Task<NotificationRuleViewDto?> GetRuleAsync(NotificationProfileScope scope, Guid? scopeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gemmer reglen for scopet efter validering og skriver i revisionsloggen. Arv sletter scopets egen regel. expectedStamp er
    /// stemplet på den regel, formularen viste, eller null, når scopet arvede. Planlægger påmindelserne igen bagefter.
    /// </summary>
    Task<NotificationRuleResultDto> SaveRuleAsync(
        NotificationProfileScope scope, Guid? scopeId, SaveNotificationRuleDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>En nøgles påmindelser (regel, trin, modtagere og hvorfor der evt. ingen sendes), eller null.</summary>
    Task<KeyExpiryPlanDto?> GetKeyPlanAsync(Guid keyId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Annullerer forældede påmindelser og lægger det aktuelle trin i kø for hver nøgle, der kan få påmindelser (alle
    /// services eller kun serviceId). Idempotent: samme trin lægges aldrig i kø to gange (A12).
    /// </summary>
    Task<ExpiryScheduleResultDto> ScheduleExpiryAsync(Guid? serviceId = null, CancellationToken cancellationToken = default);

    /// <summary>Gør de ældste hændelser i outboxen til mails og markerer dem som behandlet med en note.</summary>
    Task<OutboxDispatchResultDto> DispatchOutboxAsync(CancellationToken cancellationToken = default);
}
