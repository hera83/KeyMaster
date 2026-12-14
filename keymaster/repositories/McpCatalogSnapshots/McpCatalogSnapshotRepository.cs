using keymaster.Data;
using keymaster.Repositories.McpCatalogSnapshots.Dtos;
using keymaster.Repositories.McpCatalogSnapshots.Interfaces;
using keymaster.Repositories.McpCatalogSnapshots.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.McpCatalogSnapshots;

/// <summary>MCP-kataloger og ændringerne mellem dem. Kun komplette kataloger gemmes, og kun de seneste KeepPerService pr. service.</summary>
public class McpCatalogSnapshotRepository(KeyMasterDbContext dbContext) : IMcpCatalogSnapshotRepository
{
    /// <summary>Så mange kataloger gemmes pr. service. Ændringerne bevares, også når deres katalog ryddes op.</summary>
    public const int KeepPerService = 20;

    public const int MaxChanges = 500;

    public Task<McpCatalogSnapshotDto?> GetLatestAsync(Guid serviceId, CancellationToken cancellationToken = default) =>
        dbContext.McpCatalogSnapshots.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .OrderByDescending(x => x.DiscoveredAt).ThenByDescending(x => x.Id)
            .Select(McpCatalogSnapshotMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<bool> TouchAsync(Guid snapshotId, DateTime seenAt, CancellationToken cancellationToken = default) =>
        await dbContext.McpCatalogSnapshots.Where(x => x.Id == snapshotId)
            .ExecuteUpdateAsync(x => x
                .SetProperty(s => s.LastSeenAt, seenAt)
                .SetProperty(s => s.SeenCount, s => s.SeenCount + 1), cancellationToken) > 0;

    public async Task<List<McpCatalogSummaryDto>> GetLatestSummariesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        return (await dbContext.McpCatalogSnapshots.AsNoTracking()
            .Where(x => serviceIds.Contains(x.ServiceId) &&
                        !dbContext.McpCatalogSnapshots.Any(n => n.ServiceId == x.ServiceId && n.DiscoveredAt > x.DiscoveredAt))
            .Select(McpCatalogSnapshotMapper.ToSummaryDtoExpression)
            .ToListAsync(cancellationToken))
            .GroupBy(x => x.ServiceId)
            .Select(x => x.OrderByDescending(s => s.LastSeenAt).First())
            .ToList();
    }

    public async Task<List<McpCatalogStateDto>> GetLatestStatesAsync(IReadOnlyCollection<Guid> serviceIds, CancellationToken cancellationToken = default)
    {
        if (serviceIds.Count == 0)
        {
            return [];
        }

        // Det seneste katalog pr. service (kun id, tid og antal), derefter dets ændringer med alvoren Advarsel.
        var latest = (await dbContext.McpCatalogSnapshots.AsNoTracking()
            .Where(x => serviceIds.Contains(x.ServiceId) &&
                        !dbContext.McpCatalogSnapshots.Any(n => n.ServiceId == x.ServiceId && n.DiscoveredAt > x.DiscoveredAt))
            .Select(x => new McpCatalogStateDto { ServiceId = x.ServiceId, SnapshotId = x.Id, DiscoveredAt = x.DiscoveredAt, SeenCount = x.SeenCount })
            .ToListAsync(cancellationToken))
            .GroupBy(x => x.ServiceId)
            .Select(x => x.OrderByDescending(s => s.SnapshotId).First())
            .ToList();
        if (latest.Count == 0)
        {
            return latest;
        }

        var snapshotIds = latest.Select(x => (Guid?)x.SnapshotId).ToList();
        var warnings = (await dbContext.McpCatalogChanges.AsNoTracking()
            .Where(x => snapshotIds.Contains(x.SnapshotId) && x.Severity == Data.Models.McpChangeSeverity.Warning)
            .OrderBy(x => x.ItemName)
            .Select(McpCatalogSnapshotMapper.ToChangeDtoExpression)
            .ToListAsync(cancellationToken)).ToLookup(x => x.SnapshotId);
        foreach (var state in latest)
        {
            state.Warnings = warnings[state.SnapshotId].ToList();
        }

        return latest;
    }

    public async Task<McpCatalogSnapshotDto> AddAsync(CreateMcpCatalogSnapshotDto snapshot, Guid? previousSnapshotId,
        IReadOnlyCollection<CreateMcpCatalogChangeDto> changes, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var entity = snapshot.ToEntity();
        dbContext.McpCatalogSnapshots.Add(entity);
        if (previousSnapshotId is { } previous)
        {
            dbContext.McpCatalogChanges.AddRange(changes.Select(x => x.ToEntity(snapshot.ServiceId, entity.Id, previous, snapshot.DiscoveredAt)));
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        // Kun de seneste kataloger gemmes. Ændringerne mister deres SnapshotId (ON DELETE SET NULL), men bevares.
        var keep = dbContext.McpCatalogSnapshots
            .Where(x => x.ServiceId == snapshot.ServiceId)
            .OrderByDescending(x => x.DiscoveredAt).ThenByDescending(x => x.Id)
            .Take(KeepPerService)
            .Select(x => x.Id);
        await dbContext.McpCatalogSnapshots
            .Where(x => x.ServiceId == snapshot.ServiceId && !keep.Contains(x.Id))
            .ExecuteDeleteAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return entity.ToDto();
    }

    public Task<List<McpCatalogChangeDto>> GetChangesAsync(Guid serviceId, int take, CancellationToken cancellationToken = default) =>
        dbContext.McpCatalogChanges.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .OrderByDescending(x => x.DetectedAt).ThenBy(x => x.ItemKind).ThenBy(x => x.ItemName)
            .Take(Math.Clamp(take, 1, MaxChanges))
            .Select(McpCatalogSnapshotMapper.ToChangeDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<int> CountChangesSinceAsync(Guid serviceId, DateTime since, CancellationToken cancellationToken = default) =>
        dbContext.McpCatalogChanges.CountAsync(x => x.ServiceId == serviceId && x.DetectedAt >= since, cancellationToken);

    public async Task<List<Guid>> GetLatestSnapshotIdsAsync(CancellationToken cancellationToken = default)
    {
        var snapshots = await dbContext.McpCatalogSnapshots.AsNoTracking()
            .Select(x => new { x.Id, x.ServiceId, x.CreatedAt })
            .ToListAsync(cancellationToken);
        return snapshots.GroupBy(x => x.ServiceId).Select(x => x.MaxBy(y => y.CreatedAt)!.Id).ToList();
    }

    public Task<int> DeleteChangesBeforeAsync(DateTime cutoff, CancellationToken cancellationToken = default) =>
        dbContext.McpCatalogChanges.Where(x => x.DetectedAt < cutoff).ExecuteDeleteAsync(cancellationToken);
}
