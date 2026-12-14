using keymaster.Data.Models;

namespace keymaster.Repositories.OutboxEvents.Dtos;

/// <summary>En hændelse i outboxen, der venter på at blive behandlet, med det fra hændelsen, mailen skal bruge.</summary>
public class PendingOutboxEventDto
{
    public Guid Id { get; set; }
    public OutboxEventType Type { get; set; }
    public Guid? IncidentId { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? RelatedId { get; set; }
    public string DedupKey { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public string Payload { get; set; } = string.Empty;

    /// <summary>Hændelsens løbenummer, når outbox-hændelsen handler om en hændelse.</summary>
    public int? IncidentNumber { get; set; }
    public IncidentStatus? IncidentStatus { get; set; }
    public DateTime? IncidentOpenedAt { get; set; }
    public DateTime? IncidentResolvedAt { get; set; }

    /// <summary>Hændelsens berørte grænseflader.</summary>
    public List<MonitorInterface> IncidentInterfaces { get; set; } = [];

    public string? ServiceName { get; set; }
    public ServiceEnvironment? ServiceEnvironment { get; set; }
    public string? ServiceOwnerEmail { get; set; }
}
