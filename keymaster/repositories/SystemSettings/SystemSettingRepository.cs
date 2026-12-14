using keymaster.Data;
using keymaster.Repositories.SystemSettings.Dtos;
using keymaster.Repositories.SystemSettings.Interfaces;
using keymaster.Repositories.SystemSettings.Mappers;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.SystemSettings;

public class SystemSettingRepository(KeyMasterDbContext dbContext) : ISystemSettingRepository
{
    public Task<List<SystemSettingDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        dbContext.SystemSettings.AsNoTracking()
            .OrderBy(x => x.Key)
            .Select(SystemSettingMapper.ToDtoExpression)
            .ToListAsync(cancellationToken);

    public Task<SystemSettingDto?> GetAsync(string key, CancellationToken cancellationToken = default) =>
        dbContext.SystemSettings.AsNoTracking()
            .Where(x => x.Key == key)
            .Select(SystemSettingMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<int> SaveAsync(IReadOnlyDictionary<string, string?> values, CancellationToken cancellationToken = default)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var keys = values.Keys.ToList();
        var existing = await dbContext.SystemSettings.Where(x => keys.Contains(x.Key)).ToDictionaryAsync(x => x.Key, StringComparer.Ordinal, cancellationToken);
        var changed = 0;
        foreach (var (key, value) in values)
        {
            existing.TryGetValue(key, out var entity);
            if (value is null)
            {
                if (entity is not null)
                {
                    dbContext.SystemSettings.Remove(entity);
                    changed++;
                }
            }
            else if (entity is null)
            {
                dbContext.SystemSettings.Add(SystemSettingMapper.ToEntity(key, value));
                changed++;
            }
            else if (!string.Equals(entity.Value, value, StringComparison.Ordinal))
            {
                entity.Value = value;
                changed++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changed;
    }
}
