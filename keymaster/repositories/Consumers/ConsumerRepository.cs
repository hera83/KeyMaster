using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.Consumers.Dtos;
using keymaster.Repositories.Consumers.Interfaces;
using keymaster.Repositories.Consumers.Mappers;
using keymaster.Repositories.Services.Dtos;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.Consumers;

public class ConsumerRepository(KeyMasterDbContext dbContext) : IConsumerRepository
{
    private const int SqliteConstraintUnique = 2067;

    public async Task<List<ConsumerListItemDto>> SearchAsync(ServiceAccessDto access, CancellationToken cancellationToken = default)
    {
        var consumers = await dbContext.Consumers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new ConsumerListItemDto
            {
                Id = x.Id,
                Name = x.Name,
                Type = x.Type,
                OwnerName = x.OwnerName,
                PrimaryEmail = x.PrimaryEmail
            })
            .ToListAsync(cancellationToken);

        // Kun nøgler, der findes, på services, brugeren har adgang til, og som ikke er arkiveret.
        var keys = dbContext.KeyMetadataEntries.AsNoTracking()
            .Where(x => x.ConsumerId != null && x.RemoteKey != null && x.RemoteKey.State == RemoteKeyState.Present &&
                        x.Service!.Status != ServiceStatus.Archived);
        if (!access.AllServices)
        {
            var environments = access.Environments.Distinct().ToList();
            var serviceIds = access.ServiceIds.Distinct().ToList();
            keys = keys.Where(x => environments.Contains(x.Service!.Environment) || serviceIds.Contains(x.ServiceId));
        }

        var usage = await keys
            .GroupBy(x => x.ConsumerId!.Value)
            .Select(x => new { ConsumerId = x.Key, Keys = x.Count(), Services = x.Select(k => k.ServiceId).Distinct().Count() })
            .ToListAsync(cancellationToken);

        foreach (var row in usage)
        {
            var consumer = consumers.FirstOrDefault(x => x.Id == row.ConsumerId);
            if (consumer is not null)
            {
                consumer.KeyCount = row.Keys;
                consumer.ServiceCount = row.Services;
            }
        }

        return consumers;
    }

    public Task<List<ConsumerDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.Consumers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(ConsumerMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<ConsumerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Consumers.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(ConsumerMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> CreateAsync(SaveConsumerDto dto, CancellationToken cancellationToken = default)
    {
        var name = dto.Name.Trim();
        if (await dbContext.Consumers.AnyAsync(x => x.Name == name, cancellationToken))
        {
            return (SaveConsumerResult.DuplicateName, null);
        }

        var entity = dto.ToEntity();
        dbContext.Consumers.Add(entity);
        return await SaveAsync(entity, cancellationToken);
    }

    public async Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> UpdateAsync(Guid id, SaveConsumerDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Consumers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return (SaveConsumerResult.NotFound, null);
        }

        var name = dto.Name.Trim();
        if (await dbContext.Consumers.AnyAsync(x => x.Id != id && x.Name == name, cancellationToken))
        {
            return (SaveConsumerResult.DuplicateName, null);
        }

        dto.ApplyTo(entity);
        return await SaveAsync(entity, cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Nøglerne beholdes. Koblingen fjernes eksplicit, så det ikke afhænger af, om SQLite håndhæver ON DELETE SET NULL.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await dbContext.KeyMetadataEntries.Where(x => x.ConsumerId == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ConsumerId, (Guid?)null), cancellationToken);
        var deleted = await dbContext.Consumers.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
        await transaction.CommitAsync(cancellationToken);
        return deleted;
    }

    private async Task<(SaveConsumerResult Result, ConsumerDto? Consumer)> SaveAsync(Consumer entity, CancellationToken cancellationToken)
    {
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            return (SaveConsumerResult.Success, entity.ToDto());
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: SqliteConstraintUnique })
        {
            // To samtidige requests med samme navn: det unikke indeks afviser den sidste.
            dbContext.Entry(entity).State = EntityState.Detached;
            return (SaveConsumerResult.DuplicateName, null);
        }
    }
}
