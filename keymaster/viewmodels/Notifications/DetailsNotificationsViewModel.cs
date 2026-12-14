namespace keymaster.ViewModels.Notifications;

/// <summary>Én mail med tekstudgaven og alle forsøg.</summary>
public class DetailsNotificationsViewModel
{
    public Guid Id { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string SourceText { get; set; } = string.Empty;
    public string TemplateText { get; set; } = string.Empty;
    public Guid? ServiceId { get; set; }
    public string ServiceText { get; set; } = string.Empty;
    public string StateText { get; set; } = string.Empty;
    public string StateTone { get; set; } = "gray";
    public string AttemptsText { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime DueAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? SentAt { get; set; }
    public string? MessageId { get; set; }
    public string? ErrorCode { get; set; }
    public string? LastError { get; set; }
    public string TextBody { get; set; } = string.Empty;
    public List<NotificationAttemptViewModel> Attempts { get; set; } = [];
    public bool CanRetry { get; set; }
    public bool CanCancel { get; set; }
}
