using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>En hændelse med sine berørte endpoints og servicens navn og miljø (null for KeyMasters egne hændelser).</summary>
public class IncidentDto
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public AlarmEventType EventType { get; set; }
    public AlarmPriority Priority { get; set; }
    public IncidentStatus Status { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string DedupKey { get; set; } = string.Empty;
    public string? SourceRef { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime LastChangedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool InMaintenance { get; set; }
    public DateTime? NotifiedOpenedAt { get; set; }
    public DateTime? EscalatedAt { get; set; }
    public DateTime? NotifiedResolvedAt { get; set; }
    public List<IncidentEndpointDto> Endpoints { get; set; } = [];

    public bool IsActive => Status != IncidentStatus.Resolved;
}
