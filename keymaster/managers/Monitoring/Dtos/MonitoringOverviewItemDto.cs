using keymaster.Data.Models;

namespace keymaster.Managers.Monitoring.Dtos;

/// <summary>Én service på siden Overvågning.</summary>
public sealed class MonitoringOverviewItemDto
{
    public Guid ServiceId { get; init; }
    public string Name { get; init; } = string.Empty;
    public ServiceEnvironment Environment { get; init; }
    public string? Group { get; init; }
    public string? OwnerName { get; init; }
    public ServiceStatus ServiceStatus { get; init; }
    public InterfaceStatusDto Interfaces { get; init; } = new();
    public List<AvailabilityBarDto> Hours { get; init; } = [];
    public double? Availability24h { get; init; }
}
