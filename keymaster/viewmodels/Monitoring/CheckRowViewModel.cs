using keymaster.Data.Models;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Én kontrol i tabellerne på fanerne og under Kontrolindstillinger.</summary>
public class CheckRowViewModel
{
    public MonitorCheckKind Kind { get; set; }
    public string KindText { get; set; } = string.Empty;
    public string KindDescription { get; set; } = string.Empty;
    public MonitorStatusViewModel Status { get; set; } = new();
    public bool Exists { get; set; }
    public bool Enabled { get; set; }
    public string? TargetUrl { get; set; }
    public DateTime? LastRunAt { get; set; }
    public DateTime? NextRunAt { get; set; }
    public DateTime? LastSuccessAt { get; set; }
    public string IntervalText { get; set; } = "–";
    public string TimeoutText { get; set; } = "–";
    public string ExpectedStatusText { get; set; } = "–";
    public string ThresholdText { get; set; } = "–";
    public string LastDurationText { get; set; } = "–";
    public string? LastHttpStatusText { get; set; }
    public int ConsecutiveFailures { get; set; }
    public string? Path { get; set; }
}
