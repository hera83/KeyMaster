using keymaster.Data.Models;

namespace keymaster.Repositories.MonitorChecks.Dtos;

/// <summary>En kontrol med indstillinger, plan og seneste resultat.</summary>
public class MonitorCheckDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public MonitorCheckKind Kind { get; set; }
    public bool Enabled { get; set; }
    public int IntervalSeconds { get; set; }
    public int TimeoutSeconds { get; set; }
    public int? ExpectedStatus { get; set; }
    public int DegradedThresholdMs { get; set; }
    public string? Path { get; set; }
    public DateTime NextRunAt { get; set; }
    public string? LeaseOwner { get; set; }
    public DateTime? LeaseExpiresAt { get; set; }
    public DateTime? LastRunAt { get; set; }
    public MonitorStatus? LastStatus { get; set; }
    public MonitorReason? LastReason { get; set; }
    public string? LastMessage { get; set; }
    public int? LastHttpStatus { get; set; }
    public long? LastDurationMs { get; set; }
    public DateTime? LastSuccessAt { get; set; }
    public int ConsecutiveFailures { get; set; }
    public int ConsecutiveSuccesses { get; set; }
    public DateTime? CertificateNotAfter { get; set; }
}
