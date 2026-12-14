using keymaster.Data.Models;

namespace keymaster.Repositories.MaintenanceWindows.Dtos;

/// <summary>Et vedligeholdelsesvindue med servicens navn og miljø, når det gælder én service.</summary>
public class MaintenanceWindowDto
{
    public Guid Id { get; set; }
    public AlarmScope Scope { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public ServiceEnvironment? ServiceEnvironment { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? EndedEarlyAt { get; set; }
    public string? EndedEarlyBy { get; set; }

    public bool IsActive(DateTime now) => StartAt <= now && now < EndAt;

    /// <summary>Dækker vinduet servicen? Null dækker KeyMasters egne hændelser, som kun vinduer for alle services dækker.</summary>
    public bool Covers(Guid? serviceId, ServiceEnvironment? environment) => Scope switch
    {
        AlarmScope.All => true,
        AlarmScope.Environment => environment is not null && environment == Environment,
        AlarmScope.Service => serviceId is not null && serviceId == ServiceId,
        _ => false
    };
}
