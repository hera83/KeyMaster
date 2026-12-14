using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Repositories.MaintenanceWindows.Dtos;
using keymaster.Repositories.MaintenanceWindows.Interfaces;
using keymaster.Repositories.MaintenanceWindows.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.MaintenanceWindows;

/// <summary>Vedligeholdelsesvinduerne. Vinduer slettes ikke: et vindue afsluttes eller aflyses ved at flytte slut.</summary>
public class MaintenanceWindowRepository(KeyMasterDbContext dbContext) : IMaintenanceWindowRepository
{
    public Task<List<MaintenanceWindowDto>> GetActiveAsync(DateTime now, CancellationToken cancellationToken = default) =>
        dbContext.MaintenanceWindows.AsNoTracking()
            .Where(x => x.StartAt <= now && x.EndAt > now)
            .OrderBy(x => x.StartAt)
            .Select(MaintenanceWindowMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<List<MaintenanceWindowDto>> GetRecentAsync(DateTime endedSince, CancellationToken cancellationToken = default) =>
        dbContext.MaintenanceWindows.AsNoTracking()
            .Where(x => x.EndAt > endedSince)
            .OrderByDescending(x => x.StartAt)
            .Take(200)
            .Select(MaintenanceWindowMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<MaintenanceWindowDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.MaintenanceWindows.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(MaintenanceWindowMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<MaintenanceWindowDto> CreateAsync(CreateMaintenanceWindowDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.MaintenanceWindows.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await GetByIdAsync(entity.Id, cancellationToken))!;
    }

    public async Task<bool> EndAsync(Guid id, DateTime now, string endedBy, CancellationToken cancellationToken = default)
    {
        var by = endedBy.Length <= IncidentConfiguration.ActorLength ? endedBy : endedBy[..IncidentConfiguration.ActorLength];
        return await dbContext.MaintenanceWindows
            .Where(x => x.Id == id && x.EndAt > now && x.EndAt > x.StartAt)
            .ExecuteUpdateAsync(x => x
                .SetProperty(w => w.EndAt, w => w.StartAt > now ? w.StartAt : now)
                .SetProperty(w => w.EndedEarlyAt, now)
                .SetProperty(w => w.EndedEarlyBy, by)
                .SetProperty(w => w.UpdatedAt, DateTime.UtcNow), cancellationToken) > 0;
    }
}
