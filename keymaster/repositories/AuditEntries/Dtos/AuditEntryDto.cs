using keymaster.Data.Models;

namespace keymaster.Repositories.AuditEntries.Dtos;

public class AuditEntryDto
{
    public Guid Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? ActorId { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? TargetType { get; set; }
    public string? TargetId { get; set; }
    public string? TargetName { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? Environment { get; set; }
    public string? CorrelationId { get; set; }
    public AuditResult Result { get; set; }
    public string? Reason { get; set; }
    public string? Changes { get; set; }
}
