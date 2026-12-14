namespace keymaster.ViewModels.Monitoring;

public class MonitoringListItemViewModel
{
    public Guid ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string EnvironmentText { get; set; } = string.Empty;
    public string? Group { get; set; }
    public MonitorStatusViewModel Overall { get; set; } = new();
    public MonitorStatusViewModel KeyController { get; set; } = new();
    public MonitorStatusViewModel Rest { get; set; } = new();
    public MonitorStatusViewModel Mcp { get; set; } = new();
    public MonitorStatusViewModel Tls { get; set; } = new();
    public AvailabilityViewModel Availability { get; set; } = new();
}
