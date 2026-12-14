using keymaster.Data.Models;

namespace keymaster.Repositories.NotificationJobs.Dtos;

/// <summary>
/// En ny mail til én modtager med færdigt renderet emne og indhold. Er LeaseOwner sat, oprettes mailen allerede claimet
/// (State = Sending), så den kan sendes med det samme (testmails).
/// </summary>
public class CreateNotificationJobDto
{
    public NotificationSource Source { get; set; }
    public EmailTemplateType TemplateType { get; set; }
    public int TemplateVersion { get; set; }
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string TextBody { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
    public Guid? ServiceId { get; set; }
    public Guid? RelatedId { get; set; }
    public int? ExpiryRevision { get; set; }
    public string? DedupKey { get; set; }
    public DateTime DueAt { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public string? LeaseOwner { get; set; }
    public DateTime? LeaseUntil { get; set; }
}
