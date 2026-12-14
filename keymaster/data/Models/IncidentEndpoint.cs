namespace keymaster.Data.Models;

/// <summary>Et berørt endpoint i en hændelse med sin egen status, så de enkelte grænseflader ikke skjules af hændelsen.</summary>
public class IncidentEndpoint : EntityBase
{
    public Guid IncidentId { get; set; }
    public Incident? Incident { get; set; }

    public MonitorInterface Interface { get; set; }
    public IncidentEndpointState State { get; set; } = IncidentEndpointState.Failing;

    /// <summary>Seneste status og årsag fra overvågningen (den værste af grænsefladens kontroller).</summary>
    public MonitorStatus? Status { get; set; }
    public MonitorReason? Reason { get; set; }

    /// <summary>Seneste forklaring, redigeret med SecretRedactor.</summary>
    public string? Message { get; set; }

    public DateTime FirstFailedAt { get; set; }
    public DateTime LastFailedAt { get; set; }
    public DateTime? RecoveredAt { get; set; }
}
