namespace keymaster.ViewModels.Alarms;

/// <summary>Et berørt endpoint i en hændelse.</summary>
public class IncidentEndpointViewModel
{
    public string InterfaceText { get; set; } = string.Empty;
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
    public string? StatusText { get; set; }
    public string? ReasonText { get; set; }
    public string? Message { get; set; }
    public DateTime FirstFailedAt { get; set; }
    public DateTime? RecoveredAt { get; set; }
}
