namespace keymaster.ViewModels.Audit;

public class AuditEntryListItemViewModel
{
    public Guid Id { get; set; }
    public DateTime OccurredAt { get; set; }
    public string ActionName { get; set; } = string.Empty;
    public string TargetText { get; set; } = string.Empty;
    public string ActorName { get; set; } = string.Empty;
    public string ResultName { get; set; } = string.Empty;
    public string ResultTone { get; set; } = "gray";
    public string? Reason { get; set; }
}
