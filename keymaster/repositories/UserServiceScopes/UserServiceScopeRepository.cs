using keymaster.Data;
using keymaster.Repositories.UserServiceScopes.Dtos;
using keymaster.Repositories.UserServiceScopes.Interfaces;
using keymaster.Repositories.UserServiceScopes.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.UserServiceScopes;

public class UserServiceScopeRepository(KeyMasterDbContext dbContext) : IUserServiceScopeRepository
{
    public async Task<UserServiceAccessDto> GetByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var scopes = await dbContext.UserServiceScopes.AsNoTracking().Where(x => x.UserId == userId).ToListAsync(cancellationToken);
        return scopes.ToDto();
    }

    public async Task<bool> ReplaceAsync(Guid userId, UserServiceAccessDto access, CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        if (!await dbContext.Users.AnyAsync(x => x.Id == userId, cancellationToken))
        {
            return false;
        }

        var requested = access.ServiceIds.Distinct().ToList();
        var existingServiceIds = await dbContext.Services.Where(x => requested.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
        var cleaned = new UserServiceAccessDto { Environments = access.Environments, ServiceIds = existingServiceIds };

        await dbContext.UserServiceScopes.Where(x => x.UserId == userId).ExecuteDeleteAsync(cancellationToken);
        dbContext.UserServiceScopes.AddRange(cleaned.ToEntities(userId));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
