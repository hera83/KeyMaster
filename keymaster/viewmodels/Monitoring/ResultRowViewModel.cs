namespace keymaster.ViewModels.Monitoring;

/// <summary>Én måling i historikken.</summary>
public class ResultRowViewModel
{
    public DateTime StartedAt { get; set; }
    public string KindText { get; set; } = string.Empty;
    public MonitorStatusViewModel Status { get; set; } = new();
    public string HttpStatusText { get; set; } = "–";
    public string DurationText { get; set; } = "–";
    public string? ProtocolVersion { get; set; }
    public bool Manual { get; set; }
}
