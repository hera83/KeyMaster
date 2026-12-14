namespace keymaster.ViewModels.Home;

/// <summary>En hændelse i Seneste alarmer.</summary>
public class DashboardIncidentViewModel
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string PriorityText { get; set; } = string.Empty;
    public string PriorityTone { get; set; } = "gray";
    public string StatusText { get; set; } = string.Empty;
    public DateTime OpenedAt { get; set; }
}
