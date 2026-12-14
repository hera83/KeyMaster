using keymaster.Managers.Incidents.Dtos;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Incidents.Interfaces;

public interface IIncidentManager
{
    /// <summary>
    /// Vurderer alle aktive services (og KeyMasters egne job) og åbner, opdaterer og løser hændelser efter alarmreglerne.
    /// Kører under den globale lease alarms:evaluate, så kun én evaluering kører ad gangen. Idempotent: kører den igen
    /// uden nye målinger, ændres intet.
    /// </summary>
    Task<IncidentEvaluationResultDto> EvaluateAsync(CancellationToken cancellationToken = default);

    /// <summary>Hændelser for de services, brugeren har adgang til, og KeyMasters egne hændelser, med nøgletal (løst de seneste 7 dage).</summary>
    Task<IncidentListDto> SearchAsync(ServiceAccessDto access, SearchIncidentsDto search, CancellationToken cancellationToken = default);

    Task<IncidentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Hændelsen med tidslinje og notifikationer i outboxen.</summary>
    Task<IncidentDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Kvitterer en åben hændelse (stopper eskalering, ændrer ikke status på endpoints) og skriver i revisionsloggen.</summary>
    Task<IncidentActionResult> AcknowledgeAsync(Guid id, IncidentNoteDto note, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer en driftskommentar til tidslinjen og skriver i revisionsloggen.</summary>
    Task<IncidentActionResult> CommentAsync(Guid id, IncidentNoteDto note, CancellationToken cancellationToken = default);

    /// <summary>Fanen Historik: servicens hændelser, synkroniseringer og handlinger i revisionsloggen, nyeste først.</summary>
    Task<List<ServiceHistoryEntryDto>> GetServiceHistoryAsync(Guid serviceId, CancellationToken cancellationToken = default);
}
