namespace keymaster.ViewModels.Alarms;

/// <summary>En notifikation i outboxen.</summary>
public class IncidentNotificationViewModel
{
    public string TypeText { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
}
