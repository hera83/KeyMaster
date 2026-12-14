namespace keymaster.Data.Models;

/// <summary>
/// Planlagt vedligeholdelse. Målingerne fortsætter, men hændelser i vinduet markeres, og deres notifikationer undertrykkes.
/// Når vinduet slutter, vurderes hændelserne igen. Tiderne er UTC (indtastes i KeyMaster:TimeZone).
/// </summary>
public class MaintenanceWindow : EntityBase
{
    public AlarmScope Scope { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }

    public DateTime StartAt { get; set; }

    /// <summary>Slut (eksklusiv). Afsluttes vinduet før tid, sættes den til tidspunktet.</summary>
    public DateTime EndAt { get; set; }

    public string Reason { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public Guid? CreatedById { get; set; }

    public DateTime? EndedEarlyAt { get; set; }
    public string? EndedEarlyBy { get; set; }
}
