namespace keymaster.ViewModels.Alarms;

/// <summary>En række i listen over hændelser.</summary>
public class IncidentListItemViewModel
{
    public Guid Id { get; set; }
    public string NumberText { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string? ServiceName { get; set; }
    public string? EnvironmentText { get; set; }
    public string EventTypeText { get; set; } = string.Empty;
    public string PriorityText { get; set; } = string.Empty;
    public string PriorityTone { get; set; } = "gray";
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public bool InMaintenance { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
