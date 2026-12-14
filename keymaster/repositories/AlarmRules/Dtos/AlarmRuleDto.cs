using keymaster.Data.Models;

namespace keymaster.Repositories.AlarmRules.Dtos;

/// <summary>En alarmregel med servicens navn, når den gælder én service.</summary>
public class AlarmRuleDto
{
    public Guid Id { get; set; }
    public AlarmEventType EventType { get; set; }
    public AlarmScope Scope { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public ServiceEnvironment? ServiceEnvironment { get; set; }
    public AlarmPriority Priority { get; set; }
    public bool Enabled { get; set; }
    public int FailureThreshold { get; set; }
    public int RecoveryThreshold { get; set; }
    public int? EscalateAfterMinutes { get; set; }
    public int? ThresholdDays { get; set; }
    public string? Recipients { get; set; }
    public Guid ConcurrencyStamp { get; set; }
    public DateTime UpdatedAt { get; set; }
}
