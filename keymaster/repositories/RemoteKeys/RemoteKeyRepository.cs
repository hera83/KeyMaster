using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.RemoteKeys.Interfaces;
using keymaster.Repositories.RemoteKeys.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.RemoteKeys;

public class RemoteKeyRepository(KeyMasterDbContext dbContext) : IRemoteKeyRepository
{
    public const int MaxPageSize = 500;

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

    public Task<RemoteKeyDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.RemoteKeys.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(RemoteKeyMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<RemoteKeyDto?> GetByRemoteIdAsync(Guid serviceId, Guid remoteId, CancellationToken cancellationToken = default) =>
        dbContext.RemoteKeys.AsNoTracking()
            .Where(x => x.ServiceId == serviceId && x.RemoteId == remoteId)
            .Select(RemoteKeyMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<RemoteKeySearchResultDto> SearchAsync(SearchRemoteKeysDto search, CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, search.Page);
        var pageSize = Math.Clamp(search.PageSize, 1, MaxPageSize);
        var now = search.Now;

        var query = dbContext.RemoteKeys.AsNoTracking().Where(x => x.Service!.Status != ServiceStatus.Archived);
        if (!search.Access.AllServices)
        {
            var environments = search.Access.Environments.Distinct().ToList();
            var serviceIds = search.Access.ServiceIds.Distinct().ToList();
            query = query.Where(x => environments.Contains(x.Service!.Environment) || serviceIds.Contains(x.ServiceId));
        }
        if (search.ServiceId is { } serviceId)
        {
            query = query.Where(x => x.ServiceId == serviceId);
        }
        if (search.ConsumerId is { } consumerId)
        {
            query = query.Where(x => x.Metadata!.ConsumerId == consumerId);
        }
        if (!string.IsNullOrWhiteSpace(search.Text))
        {
            var pattern = "%" + EscapeLike(search.Text.Trim()) + "%";
            query = query.Where(x =>
                EF.Functions.Like(x.Name, pattern, "\\") ||
                EF.Functions.Like(x.KeyPreview, pattern, "\\") ||
                EF.Functions.Like(x.ContactName ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.ContactNote ?? string.Empty, pattern, "\\") ||
                EF.Functions.Like(x.Service!.Name, pattern, "\\") ||
                EF.Functions.Like(x.Metadata!.Consumer!.Name ?? string.Empty, pattern, "\\"));
        }

        // Samme regler og rækkefølge som RemoteKeyMapper.StatusOf.
        query = search.Status switch
        {
            KeyStatus.Revoked => query.Where(x => x.Metadata!.RevokedAt != null),
            KeyStatus.Removed => query.Where(x => x.Metadata!.RevokedAt == null && x.State == RemoteKeyState.Removed),
            KeyStatus.UnknownOutcome => query.Where(x => x.Metadata!.RevokedAt == null && x.State == RemoteKeyState.Present &&
                                                         x.Metadata!.PendingOperation != null),
            KeyStatus.Inactive => query.Where(x => x.Metadata!.RevokedAt == null && x.State == RemoteKeyState.Present &&
                                                   x.Metadata!.PendingOperation == null && !x.IsActive),
            KeyStatus.Expired => query.Where(x => x.Metadata!.RevokedAt == null && x.State == RemoteKeyState.Present &&
                                                  x.Metadata!.PendingOperation == null && x.IsActive && x.ExpiresAt != null && x.ExpiresAt <= now),
            KeyStatus.Active => query.Where(x => x.Metadata!.RevokedAt == null && x.State == RemoteKeyState.Present &&
                                                 x.Metadata!.PendingOperation == null && x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > now)),
            _ => query
        };

        if (search.ExpiresBefore is { } expiresBefore)
        {
            query = query.Where(x => x.ExpiresAt != null && x.ExpiresAt <= expiresBefore);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var ordered = search.ExpiresBefore is null
            ? query.OrderBy(x => x.Service!.Name).ThenBy(x => x.Service!.Environment).ThenBy(x => x.Name).ThenBy(x => x.RemoteId)
            : query.OrderBy(x => x.ExpiresAt).ThenBy(x => x.Service!.Name).ThenBy(x => x.Name).ThenBy(x => x.RemoteId);
        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(RemoteKeyMapper.ToListItemExpression)
            .ToListAsync(cancellationToken);

        foreach (var item in items)
        {
            item.Status = RemoteKeyMapper.StatusOf(item.State, item.IsActive, item.ExpiresAt, item.PendingOperation, item.RevokedAt, now);
        }

        return new RemoteKeySearchResultDto { Items = items, TotalCount = totalCount, Page = page, PageSize = pageSize };
    }

    public async Task<Dictionary<Guid, int>> CountActiveByServiceAsync(
        IReadOnlyCollection<Guid> serviceIds, DateTime now, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        var ids = serviceIds.Distinct().ToList();

        // Samme regel som KeyStatus.Active i SearchAsync, så tallene passer med listen.
        return await dbContext.RemoteKeys.AsNoTracking()
            .Where(x => ids.Contains(x.ServiceId) && x.Metadata!.RevokedAt == null && x.State == RemoteKeyState.Present &&
                        x.Metadata!.PendingOperation == null && x.IsActive && (x.ExpiresAt == null || x.ExpiresAt > now))
            .GroupBy(x => x.ServiceId)
            .Select(x => new { ServiceId = x.Key, Count = x.Count() })
            .ToDictionaryAsync(x => x.ServiceId, x => x.Count, cancellationToken);
    }

    public async Task<RemoteKeyDto> UpsertAsync(Guid serviceId, RemoteKeySnapshotItemDto key, DateTime seenAt, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.RemoteKeys.FirstOrDefaultAsync(x => x.ServiceId == serviceId && x.RemoteId == key.RemoteId, cancellationToken);
        if (entity is null)
        {
            entity = key.ToEntity(serviceId, seenAt);
            dbContext.RemoteKeys.Add(entity);
        }
        else
        {
            key.ApplyTo(entity);
            entity.State = RemoteKeyState.Present;
            entity.RemovedAt = null;
            entity.LastSeenAt = seenAt;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<List<KeyNotificationTargetDto>> GetNotificationTargetsAsync(SearchKeyNotificationTargetsDto search, CancellationToken cancellationToken = default)
    {
        var query = dbContext.RemoteKeys.AsNoTracking();
        if (search.KeyId is { } keyId)
        {
            query = query.Where(x => x.Id == keyId);
        }

        if (search.ServiceId is { } serviceId)
        {
            query = query.Where(x => x.ServiceId == serviceId);
        }

        if (search.OnlyEligible)
        {
            query = query.Where(RemoteKeyMapper.CanGetRemindersExpression);
        }

        if (search.ExpiresFrom is { } from)
        {
            query = query.Where(x => x.ExpiresAt >= from);
        }

        if (search.ExpiresBefore is { } before)
        {
            query = query.Where(x => x.ExpiresAt < before);
        }

        return query
            .OrderBy(x => x.ExpiresAt)
            .Select(x => new KeyNotificationTargetDto
            {
                Id = x.Id,
                ServiceId = x.ServiceId,
                Name = x.Name,
                IsActive = x.IsActive,
                State = x.State,
                ExpiresAt = x.ExpiresAt,
                ExpiryRevision = x.ExpiryRevision,
                RevokedAt = x.Metadata == null ? null : x.Metadata.RevokedAt,
                IsSystemKey = x.Metadata != null && x.Metadata.IsSystemKey,
                ContactName = x.ContactName,
                OwnerEmail = x.Metadata == null ? null : x.Metadata.OwnerEmail,
                SecondaryEmail = x.Metadata == null ? null : x.Metadata.SecondaryEmail,
                ConsumerName = x.Metadata == null || x.Metadata.Consumer == null ? null : x.Metadata.Consumer.Name,
                ConsumerOwnerName = x.Metadata == null || x.Metadata.Consumer == null ? null : x.Metadata.Consumer.OwnerName,
                ConsumerPrimaryEmail = x.Metadata == null || x.Metadata.Consumer == null ? null : x.Metadata.Consumer.PrimaryEmail,
                ConsumerSecondaryEmail = x.Metadata == null || x.Metadata.Consumer == null ? null : x.Metadata.Consumer.SecondaryEmail,
                ServiceName = x.Service!.Name,
                ServiceEnvironment = x.Service.Environment,
                ServiceStatus = x.Service.Status,
                ServiceOwnerEmail = x.Service.OwnerEmail,
                KeysStale = x.Service.KeysStale,
                KeysSyncedAt = x.Service.KeysSyncedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MarkRemovedAsync(Guid id, DateTime removedAt, CancellationToken cancellationToken = default) =>
        await dbContext.RemoteKeys
            .Where(x => x.Id == id && x.State == RemoteKeyState.Present)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.State, RemoteKeyState.Removed)
                .SetProperty(x => x.RemovedAt, removedAt)
                .SetProperty(x => x.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;

    private static string EscapeLike(string value) =>
        value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
