using keymaster.Data;
using keymaster.Repositories.Health.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Health;

public class HealthRepository(KeyMasterDbContext dbContext) : IHealthRepository
{
    public async Task<bool> IsDatabaseReadyAsync(CancellationToken cancellationToken = default)
    {
        if (!await dbContext.Database.CanConnectAsync(cancellationToken))
        {
            return false;
        }

        var pending = await dbContext.Database.GetPendingMigrationsAsync(cancellationToken);
        return !pending.Any();
    }
}
