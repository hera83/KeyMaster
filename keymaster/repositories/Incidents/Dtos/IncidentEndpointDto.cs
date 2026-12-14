using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>Et berørt endpoint i en hændelse.</summary>
public class IncidentEndpointDto
{
    public MonitorInterface Interface { get; set; }
    public IncidentEndpointState State { get; set; }
    public MonitorStatus? Status { get; set; }
    public MonitorReason? Reason { get; set; }
    public string? Message { get; set; }
    public DateTime FirstFailedAt { get; set; }
    public DateTime LastFailedAt { get; set; }
    public DateTime? RecoveredAt { get; set; }
}
