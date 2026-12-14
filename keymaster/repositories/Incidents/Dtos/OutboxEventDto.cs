using keymaster.Data.Models;

namespace keymaster.Repositories.Incidents.Dtos;

/// <summary>En hændelse i outboxen.</summary>
public class OutboxEventDto
{
    public Guid Id { get; set; }
    public OutboxEventType Type { get; set; }
    public Guid? IncidentId { get; set; }
    public Guid? ServiceId { get; set; }
    public string DedupKey { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public string Payload { get; set; } = string.Empty;
    public DateTime? ProcessedAt { get; set; }

    /// <summary>Hvad afsendelsen gjorde, fx hvor mange mails der blev lagt i kø, eller hvorfor ingen.</summary>
    public string? ProcessedNote { get; set; }
}
