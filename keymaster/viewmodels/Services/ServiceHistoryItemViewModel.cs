namespace keymaster.ViewModels.Services;

/// <summary>En linje i fanen Historik.</summary>
public class ServiceHistoryItemViewModel
{
    public DateTime At { get; set; }
    public string KindText { get; set; } = string.Empty;
    public string Tone { get; set; } = "gray";
    public string Title { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Actor { get; set; } = string.Empty;
    public Guid? IncidentId { get; set; }
    public Guid? AuditEntryId { get; set; }
}
