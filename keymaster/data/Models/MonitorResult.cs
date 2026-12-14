namespace keymaster.Data.Models;

/// <summary>
/// Én måling (rå). Gemmes i Monitoring:RawRetentionDays (90 dage) og samles før det i MonitorAggregates pr. time og dag.
/// Indeholder aldrig nøgler eller svarets indhold.
/// </summary>
public class MonitorResult : EntityBase
{
    public Guid CheckId { get; set; }
    public MonitorCheck? Check { get; set; }

    public Guid ServiceId { get; set; }
    public MonitorCheckKind Kind { get; set; }

    public DateTime StartedAt { get; set; }
    public long DurationMs { get; set; }
    public MonitorStatus Status { get; set; }
    public MonitorReason Reason { get; set; }
    public int? HttpStatus { get; set; }

    /// <summary>Forklaring, redigeret med SecretRedactor.</summary>
    public string? Message { get; set; }

    /// <summary>HTTP-versionen (fx 1.1) eller TLS-protokollen (fx Tls13).</summary>
    public string? ProtocolVersion { get; set; }

    public DateTime? CertificateNotAfter { get; set; }

    /// <summary>True, når en bruger startede kørslen med Kør kontroller nu.</summary>
    public bool Manual { get; set; }
}
