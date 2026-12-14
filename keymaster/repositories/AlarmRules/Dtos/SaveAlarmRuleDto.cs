using keymaster.Data.Models;

namespace keymaster.Repositories.AlarmRules.Dtos;

/// <summary>Felterne ved oprettelse og rettelse. Ved rettelse ændres type og scope ikke.</summary>
public class SaveAlarmRuleDto
{
    public AlarmEventType EventType { get; set; }
    public AlarmScope Scope { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public AlarmPriority Priority { get; set; }
    public bool Enabled { get; set; } = true;
    public int FailureThreshold { get; set; }
    public int RecoveryThreshold { get; set; }
    public int? EscalateAfterMinutes { get; set; }
    public int? ThresholdDays { get; set; }
    public string? Recipients { get; set; }
}
