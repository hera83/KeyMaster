namespace keymaster.ViewModels.Alarms;

/// <summary>Detaljer om en hændelse: felter, berørte endpoints, tidslinje og notifikationer.</summary>
public class DetailsAlarmsViewModel
{
    public Guid Id { get; set; }
    public string NumberText { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public Guid? ServiceId { get; set; }
    public string ServiceText { get; set; } = string.Empty;
    public string EventTypeText { get; set; } = string.Empty;
    public string EventTypeDescription { get; set; } = string.Empty;
    public string PriorityText { get; set; } = string.Empty;
    public string PriorityTone { get; set; } = "gray";
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public bool IsOpen { get; set; }
    public bool IsActive { get; set; }
    public bool InMaintenance { get; set; }
    public DateTime OpenedAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? EscalatedAt { get; set; }
    public string EndpointsText { get; set; } = string.Empty;
    public List<IncidentEndpointViewModel> Endpoints { get; set; } = [];
    public List<IncidentEventViewModel> Events { get; set; } = [];
    public List<IncidentNotificationViewModel> Notifications { get; set; } = [];

    /// <summary>Brugeren kan kvittere og kommentere (Administrator eller Drift med adgang til servicen).</summary>
    public bool CanOperate { get; set; }

    public AcknowledgeAlarmsViewModel Acknowledge { get; set; } = new();
    public CommentAlarmsViewModel Comment { get; set; } = new();
}
