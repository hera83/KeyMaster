namespace keymaster.Repositories.NotificationJobs.Dtos;

/// <summary>En mail med indhold og alle forsøg (nyeste først).</summary>
public class NotificationJobDetailsDto
{
    public NotificationJobDto Job { get; set; } = new();
    public string TextBody { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
    public List<NotificationAttemptDto> Attempts { get; set; } = [];
}
