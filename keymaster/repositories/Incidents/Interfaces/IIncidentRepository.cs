using keymaster.Data.Models;
using keymaster.Repositories.Incidents.Dtos;

namespace keymaster.Repositories.Incidents.Interfaces;

public interface IIncidentRepository
{
    /// <summary>Alle hændelser, der ikke er løst, med endpoints.</summary>
    Task<List<IncidentDto>> GetActiveAsync(CancellationToken cancellationToken = default);

    /// <summary>De af sourceRefs, der allerede har givet en hændelse af typen (aktiv eller løst).</summary>
    Task<HashSet<string>> GetUsedSourceRefsAsync(AlarmEventType eventType, IReadOnlyCollection<string> sourceRefs, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opretter eller opdaterer hændelsen med endpoints, nye linjer i tidslinjen og nye outbox-hændelser i én transaktion.
    /// En ny hændelse får næste nummer. Duplicate, når en aktiv hændelse med samme nøgle allerede findes.
    /// </summary>
    Task<(SaveIncidentResult Result, IncidentDto? Incident)> SaveAsync(SaveIncidentDto dto, CancellationToken cancellationToken = default);

    Task<IncidentSearchResultDto> SearchAsync(SearchIncidentsDto search, CancellationToken cancellationToken = default);

    /// <summary>Antal åbne og kvitterede hændelser og antal løst siden resolvedSince, for de synlige services (null: alle).</summary>
    Task<IncidentCountsDto> CountAsync(List<Guid>? visibleServiceIds, bool includeGlobal, DateTime resolvedSince, CancellationToken cancellationToken = default);

    Task<IncidentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Hændelsen med tidslinje og outbox, eller null.</summary>
    Task<IncidentDetailsDto?> GetDetailsAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Kvitterer atomisk en åben hændelse og skriver linjen i tidslinjen. Status på endpoints ændres ikke.</summary>
    Task<AcknowledgeIncidentResult> AcknowledgeAsync(Guid id, NewIncidentEventDto acknowledgement, CancellationToken cancellationToken = default);

    /// <summary>Tilføjer en kommentar til tidslinjen. False, hvis hændelsen ikke findes.</summary>
    Task<bool> AddCommentAsync(Guid id, NewIncidentEventDto comment, CancellationToken cancellationToken = default);

    /// <summary>
    /// Driftshistorik (retention): sletter løste hændelser, der er løst før <paramref name="cutoff"/>, med endpoints, tidslinje og
    /// behandlede outbox-hændelser. Hændelsen med det højeste nummer beholdes (så numrene aldrig bruges igen), og hændelser med
    /// ubehandlede outbox-hændelser eller en <c>SourceRef</c> i <paramref name="keepSourceRefs"/> beholdes. Returnerer antallet.
    /// </summary>
    Task<int> DeleteResolvedBeforeAsync(DateTime cutoff, IReadOnlyCollection<string> keepSourceRefs, CancellationToken cancellationToken = default);
}
