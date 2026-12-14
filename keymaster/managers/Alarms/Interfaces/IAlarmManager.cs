using keymaster.Managers.Alarms.Dtos;
using keymaster.Repositories.AlarmRules.Dtos;
using keymaster.Repositories.MaintenanceWindows.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Alarms.Interfaces;

/// <summary>Alarmregler og vedligeholdelsesvinduer. Alle ændringer valideres og skrives i revisionsloggen.</summary>
public interface IAlarmManager
{
    Task<List<AlarmRuleDto>> GetRulesAsync(CancellationToken cancellationToken = default);

    Task<AlarmRuleDto?> GetRuleAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Services, brugeren har adgang til, og som ikke er arkiveret (til valg af scope).</summary>
    Task<List<ServiceSummaryDto>> GetServicesAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    Task<ServiceDto?> GetServiceAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AlarmActionResultDto> CreateRuleAsync(SaveAlarmRuleDto dto, CancellationToken cancellationToken = default);

    /// <summary>Retter prioritet, grænser, eskalering, modtagere og om reglen er slået til. Type og scope ændres ikke.</summary>
    Task<AlarmActionResultDto> UpdateRuleAsync(Guid id, SaveAlarmRuleDto dto, Guid expectedStamp, CancellationToken cancellationToken = default);

    /// <summary>Sletter en regel for et miljø eller en service. Standardreglerne for alle services kan ikke slettes.</summary>
    Task<AlarmActionResultDto> DeleteRuleAsync(Guid id, string reason, CancellationToken cancellationToken = default);

    Task<MaintenanceListDto> GetMaintenanceAsync(ServiceAccessDto access, CancellationToken cancellationToken = default);

    Task<MaintenanceWindowDto?> GetMaintenanceWindowAsync(Guid id, CancellationToken cancellationToken = default);

    Task<AlarmActionResultDto> CreateMaintenanceAsync(CreateMaintenanceWindowDto dto, CancellationToken cancellationToken = default);

    /// <summary>Afslutter et aktivt vindue nu eller aflyser et planlagt. Hændelserne vurderes igen ved næste evaluering.</summary>
    Task<AlarmActionResultDto> EndMaintenanceAsync(Guid id, string endedBy, string reason, CancellationToken cancellationToken = default);
}
