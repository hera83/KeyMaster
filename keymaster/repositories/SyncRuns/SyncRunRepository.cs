using keymaster.Data;
using keymaster.Repositories.SyncRuns.Dtos;
using keymaster.Repositories.SyncRuns.Interfaces;
using keymaster.Repositories.SyncRuns.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.SyncRuns;

public class SyncRunRepository(KeyMasterDbContext dbContext) : ISyncRunRepository
{
    public const int MaxCount = 100;

    public async Task<SyncRunDto> StartAsync(StartSyncRunDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.SyncRuns.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<bool> CompleteAsync(Guid id, CompleteSyncRunDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.SyncRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return false;
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task<List<SyncRunDto>> GetRecentAsync(Guid serviceId, int count, CancellationToken cancellationToken = default) =>
        dbContext.SyncRuns.AsNoTracking()
            .Where(x => x.ServiceId == serviceId)
            .OrderByDescending(x => x.StartedAt).ThenByDescending(x => x.Id)
            .Take(Math.Clamp(count, 1, MaxCount))
            .Select(SyncRunMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);
}
