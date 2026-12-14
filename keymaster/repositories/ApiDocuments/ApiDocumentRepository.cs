using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.ApiDocuments.Dtos;
using keymaster.Repositories.ApiDocuments.Interfaces;
using keymaster.Repositories.ApiDocuments.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.ApiDocuments;

public class ApiDocumentRepository(KeyMasterDbContext dbContext) : IApiDocumentRepository
{
    private const int SqliteConstraintUnique = 2067;

    public Task<ApiDocumentDto?> GetByServiceIdAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.ApiDocuments.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .Select(ApiDocumentMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<List<ApiDocumentSummaryDto>> GetSummariesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        return await dbContext.ApiDocuments.AsNoTracking()
            .Where(x => serviceIds.Contains(x.ServiceId))
            .Select(ApiDocumentMapper.ToSummaryDtoExpression)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> SaveFetchedAsync(Guid serviceId, SaveFetchedApiDocumentDto dto, CancellationToken cancellationToken = default) =>
        UpsertAsync(serviceId, dto.ApplyTo, cancellationToken);

    public Task SaveFailedAsync(Guid serviceId, string sourceUrl, string error, DateTime attemptedAt, CancellationToken cancellationToken = default) =>
        UpsertAsync(serviceId, entity =>
        {
            ApiDocumentMapper.ApplyFailure(entity, sourceUrl, error, attemptedAt);
            return false;
        }, cancellationToken);

    // Én række pr. service. Opretter to samtidige hentninger rækken, fanger det unikke indeks den sidste, som så retter rækken.
    private async Task<bool> UpsertAsync(Guid serviceId, Func<ApiDocument, bool> apply, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            var entity = await dbContext.ApiDocuments.FirstOrDefaultAsync(x => x.ServiceId == serviceId, cancellationToken);
            var isNew = entity is null;
            entity ??= new ApiDocument { ServiceId = serviceId };
            var changed = apply(entity);
            if (isNew)
            {
                dbContext.ApiDocuments.Add(entity);
            }

            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
                return changed;
            }
            catch (DbUpdateException ex) when (isNew && attempt == 0 &&
                                               ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique })
            {
                dbContext.Entry(entity).State = EntityState.Detached;
            }
        }
    }
}
