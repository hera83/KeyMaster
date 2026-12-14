using keymaster.Data.Models;

namespace keymaster.Repositories.MonitorChecks.Dtos;

/// <summary>En ny kontrol med standardindstillinger og første kørsel.</summary>
public class NewMonitorCheckDto
{
    public Guid ServiceId { get; set; }
    public MonitorCheckKind Kind { get; set; }
    public int IntervalSeconds { get; set; }
    public int TimeoutSeconds { get; set; }
    public int? ExpectedStatus { get; set; }
    public int DegradedThresholdMs { get; set; }
    public DateTime NextRunAt { get; set; }
}
