using keymaster.Data.Models;

namespace keymaster.Repositories.NotificationJobs.Dtos;

public class NotificationAttemptDto
{
    public Guid Id { get; set; }
    public int Number { get; set; }
    public DateTime StartedAt { get; set; }
    public int DurationMs { get; set; }
    public NotificationAttemptOutcome Outcome { get; set; }
    public string Provider { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public int? SmtpStatusCode { get; set; }
    public string? Message { get; set; }
    public string? Actor { get; set; }
}
