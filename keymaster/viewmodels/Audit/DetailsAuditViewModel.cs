namespace keymaster.ViewModels.Audit;

public class DetailsAuditViewModel
{
    public Guid Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public string ActionName { get; set; } = string.Empty;
    public string ActionCode { get; set; } = string.Empty;
    public string ResultName { get; set; } = string.Empty;
    public string ResultTone { get; set; } = "gray";
    public string ActorName { get; set; } = string.Empty;
    public string? ActorId { get; set; }
    public string TargetText { get; set; } = string.Empty;
    public string? TargetId { get; set; }
    public string? ServiceText { get; set; }
    public string? CorrelationId { get; set; }
    public string? Reason { get; set; }
    public string? Changes { get; set; }
}
