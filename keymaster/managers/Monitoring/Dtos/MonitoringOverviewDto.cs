using keymaster.Data.Models;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Siden Overvågning: nøgletal for alle services med adgang og én side af listen.</summary>
public sealed class MonitoringOverviewDto
{
    public List<MonitoringOverviewItemDto> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }

    /// <summary>Antal services pr. samlet status (alle services med adgang, ikke kun filteret).</summary>
    public Dictionary<MonitorStatus, int> Counts { get; init; } = [];

    public int ServiceCount { get; init; }

    /// <summary>Services med mindst én aktiv kontrol, der ikke har en frisk måling.</summary>
    public int StaleCount { get; init; }

    public WorkerStatusDto Worker { get; init; } = new();
}
