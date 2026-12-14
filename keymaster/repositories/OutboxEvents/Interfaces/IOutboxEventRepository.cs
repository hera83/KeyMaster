using keymaster.Repositories.OutboxEvents.Dtos;

namespace keymaster.Repositories.OutboxEvents.Interfaces;

/// <summary>
/// Outboxen (OutboxEvents) set fra notifikationerne. Hændelserne skrives af IncidentRepository (i samme transaktion som
/// hændelsen) og af KeyManager (nøgle fornyet og tilbagekaldt). Notifikationerne læser dem og markerer dem som behandlet.
/// </summary>
public interface IOutboxEventRepository
{
    /// <summary>Gemmer en nøglehændelse. False, når en hændelse med samme DedupKey allerede findes.</summary>
    Task<bool> AddAsync(CreateOutboxEventDto dto, CancellationToken cancellationToken = default);

    /// <summary>De ældste hændelser, der ikke er behandlet, højst max.</summary>
    Task<List<PendingOutboxEventDto>> GetPendingAsync(int max, CancellationToken cancellationToken = default);

    /// <summary>Markerer hændelsen som behandlet med en kort note. False, hvis den allerede var behandlet.</summary>
    Task<bool> MarkProcessedAsync(Guid id, DateTime processedAt, string note, CancellationToken cancellationToken = default);

    /// <summary>Driftshistorik (retention): sletter behandlede hændelser, der er behandlet før <paramref name="cutoff"/>. Returnerer antallet.</summary>
    Task<int> DeleteProcessedBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default);
}
