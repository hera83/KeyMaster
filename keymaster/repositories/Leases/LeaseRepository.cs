using keymaster.Data;
using keymaster.Repositories.Leases.Dtos;
using keymaster.Repositories.Leases.Interfaces;
using keymaster.Repositories.Leases.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Leases;

/// <summary>
/// Leases med atomisk claim: ExecuteUpdate med betingelsen i WHERE (én SQL-sætning) eller en ny række, som det unikke indeks
/// på Name beskytter. To samtidige forsøg kan derfor aldrig begge få leasen.
/// </summary>
public class LeaseRepository(KeyMasterDbContext dbContext, TimeProvider timeProvider) : ILeaseRepository
{
    public async Task<bool> TryAcquireAsync(string name, string owner, TimeSpan duration, CancellationToken cancellationToken = default)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAt = now + duration;

        var claimed = await dbContext.Leases
            .Where(x => x.Name == name && (x.ExpiresAt <= now || x.Owner == owner))
            .ExecuteUpdateAsync(x => x
                .SetProperty(l => l.Owner, owner)
                .SetProperty(l => l.ExpiresAt, expiresAt)
                .SetProperty(l => l.UpdatedAt, now), cancellationToken);
        if (claimed > 0)
        {
            return true;
        }

        if (await dbContext.Leases.AnyAsync(x => x.Name == name, cancellationToken))
        {
            return false;
        }

        dbContext.Leases.Add(LeaseMapper.ToEntity(name, owner, expiresAt));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            // SQLITE_CONSTRAINT_UNIQUE: en anden tog leasen samtidig.
            dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    public async Task<bool> ReleaseAsync(string name, string owner, CancellationToken cancellationToken = default) =>
        await dbContext.Leases.Where(x => x.Name == name && x.Owner == owner).ExecuteDeleteAsync(cancellationToken) > 0;

    public Task<LeaseDto?> GetAsync(string name, CancellationToken cancellationToken = default) =>
        dbContext.Leases.AsNoTracking()
            .Where(x => x.Name == name)
            .Select(LeaseMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);
}
