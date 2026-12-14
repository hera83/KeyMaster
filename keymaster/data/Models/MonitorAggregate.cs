namespace keymaster.Data.Models;

/// <summary>
/// Målingerne for én kontrol i én time eller ét døgn (UTC). Beregnes af MonitorRetentionWorker ud fra de rå målinger
/// og gemmes i Monitoring:AggregateRetentionDays (365 dage). Oppetid = (Online + Degraded) / (Online + Degraded + Failed).
/// Unknown tæller ikke med, så tid uden målinger aldrig ser ud som oppetid.
/// </summary>
public class MonitorAggregate : EntityBase
{
    public Guid CheckId { get; set; }
    public MonitorCheck? Check { get; set; }

    public Guid ServiceId { get; set; }
    public MonitorCheckKind Kind { get; set; }

    public MonitorPeriod Period { get; set; }
    public DateTime PeriodStart { get; set; }

    public int Total { get; set; }
    public int Online { get; set; }
    public int Degraded { get; set; }

    /// <summary>Offline, Afvist, Findes ikke og Protokolfejl.</summary>
    public int Failed { get; set; }

    /// <summary>Målinger med status Ukendt (fx blokeret af KeyMaster). Tæller ikke i oppetiden.</summary>
    public int Unknown { get; set; }

    /// <summary>Timeouts vises for sig og indgår ikke i svartiden.</summary>
    public int Timeouts { get; set; }

    /// <summary>Summen og maksimum af svartiden for Online og Forringet (kun vellykkede målinger).</summary>
    public long SuccessDurationMsSum { get; set; }
    public long SuccessDurationMsMax { get; set; }
}
