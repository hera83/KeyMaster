using keymaster.Repositories.ApiDocuments.Dtos;

namespace keymaster.Repositories.ApiDocuments.Interfaces;

/// <summary>Servicernes hentede OpenAPI-dokumenter (tabellen ApiDocuments), én række pr. service.</summary>
public interface IApiDocumentRepository
{
    /// <summary>Servicens dokument med indhold, eller null, hvis der aldrig er forsøgt hentet et.</summary>
    Task<ApiDocumentDto?> GetByServiceIdAsync(Guid serviceId, CancellationToken cancellationToken = default);

    /// <summary>Dokumenterne for servicerne uden indhold.</summary>
    Task<List<ApiDocumentSummaryDto>> GetSummariesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default);

    /// <summary>Gemmer et hentet dokument. True, når indholdet er nyt eller ændret (ny hash), ellers opdateres kun tidspunkterne.</summary>
    Task<bool> SaveFetchedAsync(Guid serviceId, SaveFetchedApiDocumentDto dto, CancellationToken cancellationToken = default);

    /// <summary>Gemmer en mislykket hentning. Det forrige dokument beholdes.</summary>
    Task SaveFailedAsync(Guid serviceId, string sourceUrl, string error, DateTime attemptedAt, CancellationToken cancellationToken = default);
}
