using keymaster.ViewModels.Services;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Servicens fane REST API.</summary>
public class RestMonitoringViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public WorkerBannerViewModel Worker { get; set; } = new();
    public string? RestUrl { get; set; }
    public string? OpenApiUrl { get; set; }
    public MonitorStatusViewModel Rest { get; set; } = new();
    public CheckRowViewModel Health { get; set; } = new();
    public CheckRowViewModel Synthetic { get; set; } = new();
    public bool HasMonitorKey { get; set; }

    /// <summary>Servicen afviser overvågningsnøglen (401 eller 403) i seneste måling.</summary>
    public bool MonitorKeyRejected { get; set; }

    /// <summary>Knappen Skift overvågningsnøgle (kun administratorer).</summary>
    public MonitorKeyActionViewModel MonitorKey { get; set; } = new();
    public List<ResultRowViewModel> Results { get; set; } = [];
    public bool IsActive { get; set; }
    public bool CanOperate { get; set; }
    public bool IsAdministrator { get; set; }
}
