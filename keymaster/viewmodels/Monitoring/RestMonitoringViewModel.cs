using keymaster.ViewModels.Services;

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
    public List<ResultRowViewModel> Results { get; set; } = [];
    public bool IsActive { get; set; }
    public bool CanOperate { get; set; }
    public bool IsAdministrator { get; set; }
}
