using keymaster.Repositories.AuditEntries.Dtos;

namespace keymaster.Repositories.AuditEntries.Interfaces;

/// <summary>Revisionsloggen. Bevidst uden metoder til at rette eller slette: loggen kan kun tilføjes til.</summary>
public interface IAuditEntryRepository
{
    Task<AuditEntryDto> AddAsync(CreateAuditEntryDto dto, CancellationToken cancellationToken = default);

    Task<AuditEntrySearchResultDto> SearchAsync(SearchAuditEntriesDto search, CancellationToken cancellationToken = default);

    /// <summary>Linjerne til en eksport med samme filter som <see cref="SearchAsync"/>, nyeste først og højst <paramref name="maxRows"/> (loftet er 50.000). TotalCount er antallet uden loft.</summary>
    Task<AuditEntrySearchResultDto> ExportAsync(SearchAuditEntriesDto search, int maxRows, CancellationToken cancellationToken = default);

    Task<AuditEntryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
