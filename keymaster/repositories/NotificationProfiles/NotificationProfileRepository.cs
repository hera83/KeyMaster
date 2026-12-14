using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Data.Seeds;
using keymaster.Repositories.NotificationProfiles.Dtos;
using keymaster.Repositories.NotificationProfiles.Interfaces;
using keymaster.Repositories.NotificationProfiles.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.NotificationProfiles;

/// <summary>Mailreglerne for nøgler (NotificationProfiles): den globale og overskrivningerne pr. service og nøgle.</summary>
public class NotificationProfileRepository(KeyMasterDbContext dbContext) : INotificationProfileRepository
{
    public async Task<List<NotificationProfileDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        [.. (await WithNames().ToListAsync(cancellationToken)).Select(x => x.ToDto())];

    public async Task<NotificationProfileDto?> GetByScopeKeyAsync(string scopeKey, CancellationToken cancellationToken = default) =>
        (await WithNames().FirstOrDefaultAsync(x => x.ScopeKey == scopeKey, cancellationToken))?.ToDto();

    public async Task<(SaveNotificationProfileResult Result, NotificationProfileDto? Profile)> SaveAsync(
        NotificationProfileScope scope, Guid? scopeId, SaveNotificationProfileDto dto, Guid? expectedStamp, CancellationToken cancellationToken = default)
    {
        var exists = scope switch
        {
            NotificationProfileScope.Service => await dbContext.Services.AnyAsync(x => x.Id == scopeId, cancellationToken),
            NotificationProfileScope.Key => await dbContext.RemoteKeys.AnyAsync(x => x.Id == scopeId, cancellationToken),
            _ => true
        };
        if (!exists)
        {
            return (SaveNotificationProfileResult.NotFound, null);
        }

        var scopeKey = NotificationProfileMapper.ScopeKey(scope, scopeId);
        var entity = await dbContext.NotificationProfiles.FirstOrDefaultAsync(x => x.ScopeKey == scopeKey, cancellationToken);
        if (entity is null)
        {
            if (expectedStamp is not null)
            {
                // Formularen viste en regel, som en anden har slettet (scopet arver nu).
                return (SaveNotificationProfileResult.Concurrency, null);
            }

            if (scope == NotificationProfileScope.Global)
            {
                return (SaveNotificationProfileResult.NotFound, null);
            }

            entity = dto.ToEntity(scope, scopeId);
            dbContext.NotificationProfiles.Add(entity);
        }
        else
        {
            if (entity.ConcurrencyStamp != expectedStamp)
            {
                return (SaveNotificationProfileResult.Concurrency, null);
            }

            dto.ApplyTo(entity);
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return (SaveNotificationProfileResult.Concurrency, null);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // En anden oprettede reglen for scopet samtidig.
            dbContext.ChangeTracker.Clear();
            return (SaveNotificationProfileResult.Concurrency, null);
        }

        return (SaveNotificationProfileResult.Success, await GetByScopeKeyAsync(scopeKey, cancellationToken));
    }

    private IQueryable<NotificationProfile> WithNames() =>
        dbContext.NotificationProfiles.AsNoTracking()
            .Include(x => x.Service)
            .Include(x => x.RemoteKey).ThenInclude(x => x!.Service);

    public async Task<SaveNotificationProfileResult> DeleteAsync(string scopeKey, Guid expectedStamp, CancellationToken cancellationToken = default)
    {
        if (scopeKey == NotificationProfileSeeder.GlobalScopeKey)
        {
            return SaveNotificationProfileResult.NotFound;
        }

        var deleted = await dbContext.NotificationProfiles
            .Where(x => x.ScopeKey == scopeKey && x.ConcurrencyStamp == expectedStamp)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 1)
        {
            return SaveNotificationProfileResult.Success;
        }

        return await dbContext.NotificationProfiles.AnyAsync(x => x.ScopeKey == scopeKey, cancellationToken)
            ? SaveNotificationProfileResult.Concurrency
            : SaveNotificationProfileResult.NotFound;
    }
}
