using keymaster.Data.Models;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Monitoring;

/// <summary>Siden Overvågning.</summary>
public class IndexMonitoringViewModel
{
    public string? Q { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public MonitorStatus? Status { get; set; }
    public List<FilterOptionViewModel> EnvironmentOptions { get; set; } = [];
    public List<FilterOptionViewModel> StatusOptions { get; set; } = [];

    public List<MonitoringKpiViewModel> Kpis { get; set; } = [];
    public List<MonitoringListItemViewModel> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }

    /// <summary>Antal services med adgang (uden filter). 0 betyder ingen adgang eller ingen services.</summary>
    public int ServiceCount { get; set; }

    public bool HasAnyAccess { get; set; }
    public WorkerBannerViewModel Worker { get; set; } = new();

    public bool HasFilter => !string.IsNullOrWhiteSpace(Q) || Environment is not null || Status is not null;
}
