using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>
/// Overvågningens nye tilstand for en hændelse: felterne, alle endpoints og de nye linjer i tidslinjen og outboxen.
/// Id er null for en ny hændelse. Kvitteringen (AcknowledgedAt og AcknowledgedBy) ændres aldrig her.
/// </summary>
public class SaveIncidentDto
{
    public Guid? Id { get; set; }
    public Guid? ServiceId { get; set; }
    public AlarmEventType EventType { get; set; }
    public AlarmPriority Priority { get; set; }

    /// <summary>Open for en ny hændelse. For en eksisterende ændres status kun til Resolved, ellers beholdes Open eller Acknowledged.</summary>
    public IncidentStatus Status { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string DedupKey { get; set; } = string.Empty;
    public string? SourceRef { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime LastChangedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool InMaintenance { get; set; }
    public DateTime? NotifiedOpenedAt { get; set; }
    public DateTime? EscalatedAt { get; set; }
    public DateTime? NotifiedResolvedAt { get; set; }
    public List<IncidentEndpointDto> Endpoints { get; set; } = [];
    public List<NewIncidentEventDto> NewEvents { get; set; } = [];
    public List<NewOutboxEventDto> NewOutbox { get; set; } = [];
}
