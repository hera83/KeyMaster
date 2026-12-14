using keymaster.Repositories.AuditEntries.Dtos;

namespace keymaster.Repositories.AuditEntries.Interfaces;

/// <summary>Revisionsloggen. Bevidst uden metoder til at rette eller slette: loggen kan kun tilføjes til.</summary>
public interface IAuditEntryRepository
{
    Task<AuditEntryDto> AddAsync(CreateAuditEntryDto dto, CancellationToken cancellationToken = default);

    Task<AuditEntrySearchResultDto> SearchAsync(SearchAuditEntriesDto search, CancellationToken cancellationToken = default);

    Task<AuditEntryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
