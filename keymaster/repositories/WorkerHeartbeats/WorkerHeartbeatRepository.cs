using keymaster.Data;
using keymaster.Data.Configurations;
using keymaster.Repositories.WorkerHeartbeats.Dtos;
using keymaster.Repositories.WorkerHeartbeats.Interfaces;
using keymaster.Repositories.WorkerHeartbeats.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.WorkerHeartbeats;

public class WorkerHeartbeatRepository(KeyMasterDbContext dbContext) : IWorkerHeartbeatRepository
{
    public async Task BeatAsync(string name, string instance, DateTime startedAt, DateTime beatAt, CancellationToken cancellationToken = default)
    {
        var trimmed = WorkerHeartbeatMapper.Truncate(instance, WorkerHeartbeatConfiguration.InstanceLength);
        var updated = await dbContext.WorkerHeartbeats
            .Where(x => x.Name == name)
            .ExecuteUpdateAsync(x => x
                .SetProperty(h => h.Instance, trimmed)
                .SetProperty(h => h.StartedAt, startedAt)
                .SetProperty(h => h.BeatAt, beatAt)
                .SetProperty(h => h.UpdatedAt, DateTime.UtcNow), cancellationToken);
        if (updated > 0)
        {
            return;
        }

        dbContext.WorkerHeartbeats.Add(WorkerHeartbeatMapper.ToEntity(name, instance, startedAt, beatAt));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // En anden instans oprettede rækken samtidig. Dens hjerteslag gælder.
            dbContext.ChangeTracker.Clear();
        }
    }

    public Task<WorkerHeartbeatDto?> GetAsync(string name, CancellationToken cancellationToken = default) =>
        dbContext.WorkerHeartbeats.AsNoTracking()
            .Where(x => x.Name == name)
            .Select(WorkerHeartbeatMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
}
