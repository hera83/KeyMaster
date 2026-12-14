using keymaster.Data.Models;

namespace keymaster.Repositories.MonitorChecks.Dtos;

/// <summary>Målingerne for én kontrol i én time eller ét døgn.</summary>
public class MonitorAggregateDto
{
    public Guid CheckId { get; set; }
    public Guid ServiceId { get; set; }
    public MonitorCheckKind Kind { get; set; }
    public MonitorPeriod Period { get; set; }
    public DateTime PeriodStart { get; set; }
    public int Total { get; set; }
    public int Online { get; set; }
    public int Degraded { get; set; }
    public int Failed { get; set; }
    public int Unknown { get; set; }
    public int Timeouts { get; set; }
    public long SuccessDurationMsSum { get; set; }
    public long SuccessDurationMsMax { get; set; }
}
