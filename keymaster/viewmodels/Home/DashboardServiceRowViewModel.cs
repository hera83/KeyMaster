using keymaster.ViewModels.Monitoring;

namespace keymaster.ViewModels.Home;

/// <summary>En række i tabellen Services · samlet status.</summary>
public class DashboardServiceRowViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string EnvironmentText { get; set; } = string.Empty;

    /// <summary>Kladde eller Pauset. Tom for aktive services.</summary>
    public string? StatusText { get; set; }

    public MonitorStatusViewModel KeyController { get; set; } = new();
    public MonitorStatusViewModel Rest { get; set; } = new();
    public MonitorStatusViewModel Mcp { get; set; } = new();
    public DateTime? LastCheckedAt { get; set; }
    public string DurationText { get; set; } = "–";
    public int ActiveKeys { get; set; }
    public bool MonitoringStale { get; set; }
    public bool KeysStale { get; set; }
}
