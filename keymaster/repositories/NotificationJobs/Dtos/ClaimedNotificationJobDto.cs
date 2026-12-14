namespace keymaster.Repositories.NotificationJobs.Dtos;

/// <summary>En mail, som mailkøen har claimet (State = Sending og leasen er ejerens), med det indhold, der skal sendes.</summary>
public class ClaimedNotificationJobDto
{
    public NotificationJobDto Job { get; set; } = new();
    public string TextBody { get; set; } = string.Empty;
    public string HtmlBody { get; set; } = string.Empty;
}
