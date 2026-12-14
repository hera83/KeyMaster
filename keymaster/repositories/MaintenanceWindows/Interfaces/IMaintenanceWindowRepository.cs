using keymaster.Repositories.MaintenanceWindows.Dtos;

namespace keymaster.Repositories.MaintenanceWindows.Interfaces;

public interface IMaintenanceWindowRepository
{
    /// <summary>Vinduer, der er i gang på tidspunktet (StartAt ≤ now &lt; EndAt).</summary>
    Task<List<MaintenanceWindowDto>> GetActiveAsync(DateTime now, CancellationToken cancellationToken = default);

    /// <summary>Planlagte og aktive vinduer og dem, der er slut siden endedSince. Nyeste start først.</summary>
    Task<List<MaintenanceWindowDto>> GetRecentAsync(DateTime endedSince, CancellationToken cancellationToken = default);

    Task<MaintenanceWindowDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<MaintenanceWindowDto> CreateAsync(CreateMaintenanceWindowDto dto, CancellationToken cancellationToken = default);

    /// <summary>
    /// Afslutter et aktivt vindue nu, eller aflyser et planlagt (slut = start). False, hvis det ikke findes eller allerede er slut.
    /// </summary>
    Task<bool> EndAsync(Guid id, DateTime now, string endedBy, CancellationToken cancellationToken = default);
}
