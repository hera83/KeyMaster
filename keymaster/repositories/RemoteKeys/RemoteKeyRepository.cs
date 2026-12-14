using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.RemoteKeys.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.RemoteKeys;

public class RemoteKeyRepository(KeyMasterDbContext dbContext) : IRemoteKeyRepository
{
    public async Task<ApplySnapshotResultDto> ApplySnapshotAsync(
        Guid serviceId, IReadOnlyCollection<RemoteKeySnapshotItemDto> keys, DateTime seenAt, CancellationToken cancellationToken = default)
    {
        if (keys.Select(x => x.RemoteId).Distinct().Count() != keys.Count || keys.Any(x => x.RemoteId == Guid.Empty))
        {
            throw new ArgumentException("Et komplet svar har kun gyldige og unikke id'er.", nameof(keys));
        }

        // BEGIN IMMEDIATE: læsning og skrivning sker under samme skrivelås, så to synkroniseringer ikke blandes.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var existing = await dbContext.RemoteKeys.Where(x => x.ServiceId == serviceId).ToDictionaryAsync(x => x.RemoteId, cancellationToken);
        var result = new ApplySnapshotResultDto { KeyCount = keys.Count };

        foreach (var key in keys)
        {
            if (existing.Remove(key.RemoteId, out var entity))
            {
                var changed = key.ApplyTo(entity);
                if (entity.State == RemoteKeyState.Removed)
                {
                    // Nøglen er dukket op igen.
                    entity.State = RemoteKeyState.Present;
                    entity.RemovedAt = null;
                    changed = true;
                }

                entity.LastSeenAt = seenAt;
                if (changed)
                {
                    result.Updated++;
                }
            }
            else
            {
                dbContext.RemoteKeys.Add(key.ToEntity(serviceId, seenAt));
                result.Added++;
            }
        }

        // Det, der er tilbage, manglede i svaret. Svaret er komplet, så nøglerne er fjernet på servicen. Rækkerne bevares.
        foreach (var missing in existing.Values.Where(x => x.State == RemoteKeyState.Present))
        {
            missing.State = RemoteKeyState.Removed;
            missing.RemovedAt = seenAt;
            result.Removed++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<List<RemoteKeyDto>> GetByServiceAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.RemoteKeys.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .OrderBy(x => x.Name).ThenBy(x => x.RemoteId)
            .Select(RemoteKeyMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public async Task<RemoteKeyCountsDto> GetCountsAsync(Guid serviceId, CancellationToken cancellationToken = default)
    {
        var counts = await dbContext.RemoteKeys.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .GroupBy(x => new { x.State, x.IsActive })
            .Select(x => new { x.Key.State, x.Key.IsActive, Count = x.Count() })
            .ToListAsync(cancellationToken);

        return new RemoteKeyCountsDto
        {
            Present = counts.Where(x => x.State == RemoteKeyState.Present).Sum(x => x.Count),
            Active = counts.Where(x => x.State == RemoteKeyState.Present && x.IsActive).Sum(x => x.Count),
            Removed = counts.Where(x => x.State == RemoteKeyState.Removed).Sum(x => x.Count)
        };
    }
}
