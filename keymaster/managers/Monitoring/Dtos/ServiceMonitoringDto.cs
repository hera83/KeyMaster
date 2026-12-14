using keymaster.Repositories.MonitorChecks.Dtos;
using keymaster.Repositories.Services.Dtos;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Alt om én services overvågning (fanerne Overvågning og REST API og Kontrolindstillinger).</summary>
public sealed class ServiceMonitoringDto
{
    public ServiceDto Service { get; init; } = new();
    public List<CheckStatusDto> Checks { get; init; } = [];
    public InterfaceStatusDto Interfaces { get; init; } = new();

    /// <summary>De seneste 24 timer, ældste først.</summary>
    public List<AvailabilityBarDto> Hours { get; init; } = [];

    public double? Availability24h { get; init; }
    public double? Availability30d { get; init; }

    /// <summary>Gennemsnitlig svartid de seneste 24 timer for målinger, der var oppe.</summary>
    public long? AverageDurationMs24h { get; init; }

    public List<MonitorResultDto> RecentResults { get; init; } = [];
    public WorkerStatusDto Worker { get; init; } = new();
}
