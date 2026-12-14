namespace keymaster.ViewModels.Notifications;

public class NotificationAttemptViewModel
{
    public int Number { get; set; }
    public DateTime StartedAt { get; set; }
    public string DurationText { get; set; } = string.Empty;
    public string OutcomeText { get; set; } = string.Empty;
    public string OutcomeTone { get; set; } = "gray";
    public string? ErrorCode { get; set; }
    public string? SmtpStatusText { get; set; }
    public string? Message { get; set; }
    public string Actor { get; set; } = string.Empty;
}
