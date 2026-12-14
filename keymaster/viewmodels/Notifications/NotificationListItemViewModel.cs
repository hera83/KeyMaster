namespace keymaster.ViewModels.Notifications;

/// <summary>En mail i mailkøen eller historikken.</summary>
public class NotificationListItemViewModel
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
    public DateTime DueAt { get; set; }
    public DateTime? NextAttemptAt { get; set; }
    public DateTime? SentAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? ErrorCode { get; set; }
    public string? LastError { get; set; }
}
