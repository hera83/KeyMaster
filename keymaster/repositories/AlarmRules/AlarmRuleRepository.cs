using keymaster.Data;
using keymaster.Data.Models;
using keymaster.Repositories.AlarmRules.Dtos;
using keymaster.Repositories.AlarmRules.Interfaces;
using keymaster.Repositories.AlarmRules.Mappers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Repositories.AlarmRules;

/// <summary>Alarmreglerne. Der er højst én regel pr. type og scope (unikt index på EventType og ScopeKey).</summary>
public class AlarmRuleRepository(KeyMasterDbContext dbContext) : IAlarmRuleRepository
{
    public async Task<List<AlarmRuleDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await dbContext.AlarmRules.AsNoTracking()
            .Select(AlarmRuleMapper.ToDtoExpression)
            .ToListAsync(cancellationToken))
        .OrderBy(x => x.EventType).ThenBy(x => x.Scope).ThenBy(x => x.Environment).ThenBy(x => x.ServiceName)
        .ToList();

    public Task<AlarmRuleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.AlarmRules.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(AlarmRuleMapper.ToDtoExpression)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<(SaveAlarmRuleResult Result, AlarmRuleDto? Rule)> CreateAsync(SaveAlarmRuleDto dto, CancellationToken cancellationToken = default)
    {
        var entity = dto.ToEntity();
        dbContext.AlarmRules.Add(entity);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            dbContext.ChangeTracker.Clear();
            return (SaveAlarmRuleResult.Duplicate, null);
        }

        return (SaveAlarmRuleResult.Success, await GetByIdAsync(entity.Id, cancellationToken));
    }

    public async Task<(SaveAlarmRuleResult Result, AlarmRuleDto? Rule)> UpdateAsync(
        Guid id, SaveAlarmRuleDto dto, Guid expectedStamp, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.AlarmRules.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return (SaveAlarmRuleResult.NotFound, null);
        }

        if (entity.ConcurrencyStamp != expectedStamp)
        {
            return (SaveAlarmRuleResult.Concurrency, null);
        }

        dto.ApplyTo(entity);
        entity.ConcurrencyStamp = Guid.NewGuid();
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            dbContext.ChangeTracker.Clear();
            return (SaveAlarmRuleResult.Concurrency, null);
        }

        return (SaveAlarmRuleResult.Success, await GetByIdAsync(id, cancellationToken));
    }

    public async Task<SaveAlarmRuleResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var scope = await dbContext.AlarmRules.AsNoTracking().Where(x => x.Id == id).Select(x => (AlarmScope?)x.Scope).FirstOrDefaultAsync(cancellationToken);
        if (scope is null)
        {
            return SaveAlarmRuleResult.NotFound;
        }

        if (scope == AlarmScope.All)
        {
            return SaveAlarmRuleResult.Protected;
        }

        return await dbContext.AlarmRules.Where(x => x.Id == id && x.Scope != AlarmScope.All).ExecuteDeleteAsync(cancellationToken) > 0
            ? SaveAlarmRuleResult.Success
            : SaveAlarmRuleResult.NotFound;
    }
}
