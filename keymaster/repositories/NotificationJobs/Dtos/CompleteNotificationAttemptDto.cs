using keymaster.Data.Models;

namespace keymaster.Repositories.NotificationJobs.Dtos;

/// <summary>Et afsluttet forsøg og mailens nye tilstand. Tilstanden gemmes kun, hvis leasen stadig er Owners.</summary>
public class CompleteNotificationAttemptDto
{
    public Guid JobId { get; set; }
    public string Owner { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; }
    public int DurationMs { get; set; }
    public NotificationAttemptOutcome Outcome { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public int? SmtpStatusCode { get; set; }
    public string? Message { get; set; }
    public string? Actor { get; set; }

    public NotificationJobState NewState { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public string? MessageId { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime Now { get; set; }
}
