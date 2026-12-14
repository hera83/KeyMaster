using keymaster.Data.Models;

namespace keymaster.Repositories.MonitorChecks.Dtos;

/// <summary>Én måling.</summary>
public class MonitorResultDto
{
    public Guid Id { get; set; }
    public Guid CheckId { get; set; }
    public Guid ServiceId { get; set; }
    public MonitorCheckKind Kind { get; set; }
    public DateTime StartedAt { get; set; }
    public long DurationMs { get; set; }
    public MonitorStatus Status { get; set; }
    public MonitorReason Reason { get; set; }
    public int? HttpStatus { get; set; }
    public string? Message { get; set; }
    public string? ProtocolVersion { get; set; }
    public DateTime? CertificateNotAfter { get; set; }
    public bool Manual { get; set; }
}
