using keymaster.Repositories.AlarmRules.Dtos;

namespace keymaster.Repositories.AlarmRules.Interfaces;

public interface IAlarmRuleRepository
{
    /// <summary>Alle regler sorteret efter type og scope (alle services, miljøer, services).</summary>
    Task<List<AlarmRuleDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<AlarmRuleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(SaveAlarmRuleResult Result, AlarmRuleDto? Rule)> CreateAsync(SaveAlarmRuleDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter prioritet, grænser, eskalering, modtagere og om reglen er slået til. Type og scope ændres ikke.</summary>
    Task<(SaveAlarmRuleResult Result, AlarmRuleDto? Rule)> UpdateAsync(Guid id, SaveAlarmRuleDto dto, Guid expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>Sletter en regel for et miljø eller en service. Standardreglen (alle services) kan ikke slettes.</summary>
    Task<SaveAlarmRuleResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
