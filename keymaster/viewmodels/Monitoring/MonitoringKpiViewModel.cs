namespace keymaster.ViewModels.Monitoring;

public class MonitoringKpiViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public string Icon { get; set; } = "activity";
    public string? Tone { get; set; }
    public string? Href { get; set; }
}
