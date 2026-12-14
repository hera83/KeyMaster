using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Servicens fane Overvågning.</summary>
public class ServiceMonitoringViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public WorkerBannerViewModel Worker { get; set; } = new();
    public MonitorStatusViewModel KeyController { get; set; } = new();
    public MonitorStatusViewModel Rest { get; set; } = new();
    public MonitorStatusViewModel Mcp { get; set; } = new();
    public MonitorStatusViewModel Tls { get; set; } = new();
    public DateTime? CertificateNotAfter { get; set; }
    public AvailabilityViewModel Availability { get; set; } = new();
    public string Availability30dText { get; set; } = "–";
    public string AverageDurationText { get; set; } = "–";
    public List<CheckRowViewModel> Checks { get; set; } = [];
    public List<ResultRowViewModel> Results { get; set; } = [];
    public bool IsActive { get; set; }
    public bool CanOperate { get; set; }
}
