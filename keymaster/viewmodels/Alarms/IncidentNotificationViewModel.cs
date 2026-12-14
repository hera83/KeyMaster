namespace keymaster.ViewModels.Alarms;

/// <summary>En notifikation i outboxen.</summary>
public class IncidentNotificationViewModel
{
    public string TypeText { get; set; } = string.Empty;
    public DateTime OccurredAt { get; set; }
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";

    /// <summary>Hvad afsendelsen gjorde, fx "2 mails lagt i kø", eller null, mens den venter.</summary>
    public string? Note { get; set; }
}
