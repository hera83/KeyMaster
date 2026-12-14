using keymaster.Data.Models;
using keymaster.Repositories.NotificationProfiles.Dtos;

namespace keymaster.Repositories.NotificationProfiles.Interfaces;

public interface INotificationProfileRepository
{
    /// <summary>Alle mailregler (den globale og overskrivningerne). Tabellen er lille, så planlægningen henter alle på én gang.</summary>
    Task<List<NotificationProfileDto>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Reglen for scopet ("global", "service:{id}" eller "key:{id}"), eller null, hvis scopet arver.</summary>
    Task<NotificationProfileDto?> GetByScopeKeyAsync(string scopeKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opretter eller retter reglen for scopet. expectedStamp er null, når formularen ikke havde en regel (scopet arvede): findes
    /// der en nu, er det en konflikt. Ellers skal stemplet passe. Servicen eller nøglen skal findes.
    /// </summary>
    Task<(SaveNotificationProfileResult Result, NotificationProfileDto? Profile)> SaveAsync(
        NotificationProfileScope scope, Guid? scopeId, SaveNotificationProfileDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>Sletter en service- eller nøgleregel, så scopet arver igen. Den globale regel kan ikke slettes.</summary>
    Task<SaveNotificationProfileResult> DeleteAsync(string scopeKey, Guid expectedStamp, CancellationToken cancellationToken = default);
}
