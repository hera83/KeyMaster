using keymaster.Data.Models;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Filter og paging på siden Overvågning.</summary>
public sealed class MonitoringOverviewQueryDto
{
    public string? Text { get; init; }
    public ServiceEnvironment? Environment { get; init; }

    /// <summary>Kun services med denne samlede status.</summary>
    public MonitorStatus? Status { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
    public ServiceAccessDto Access { get; init; } = new();
}
