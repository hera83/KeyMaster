using keymaster.Data;
using keymaster.Repositories.AllowedDestinations.Dtos;
using keymaster.Repositories.AllowedDestinations.Interfaces;
using keymaster.Repositories.AllowedDestinations.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.AllowedDestinations;

public class AllowedDestinationRepository(KeyMasterDbContext dbContext) : IAllowedDestinationRepository
{
    public Task<List<AllowedDestinationDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.AllowedDestinations.AsNoTracking()
            .OrderBy(x => x.Host).ThenBy(x => x.Port)
            .Select(AllowedDestinationMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<AllowedDestinationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AllowedDestinations.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(AllowedDestinationMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<AllowedDestinationDto?> CreateAsync(SaveAllowedDestinationDto dto, CancellationToken cancellationToken = default)
    {
        if (await ExistsAsync(null, dto, cancellationToken))
        {
            return null;
        }

        var entity = dto.ToEntity();
        dbContext.AllowedDestinations.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return entity.ToDto();
    }

    public async Task<(SaveAllowedDestinationResult Result, AllowedDestinationDto? Destination)> UpdateAsync(
        Guid id, SaveAllowedDestinationDto dto, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AllowedDestinations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return (SaveAllowedDestinationResult.NotFound, null);
        }

        if (await ExistsAsync(id, dto, cancellationToken))
        {
            return (SaveAllowedDestinationResult.Duplicate, null);
        }

        dto.ApplyTo(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        return (SaveAllowedDestinationResult.Success, entity.ToDto());
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.AllowedDestinations.Where(x => x.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;

    private Task<bool> ExistsAsync(Guid? exceptId, SaveAllowedDestinationDto dto, CancellationToken cancellationToken)
    {
        var host = dto.Host.Trim();
        return dbContext.AllowedDestinations.AnyAsync(
            x => x.Id != exceptId && x.Host == host && x.Port == dto.Port && x.Purpose == dto.Purpose,
            cancellationToken);
    }
}
