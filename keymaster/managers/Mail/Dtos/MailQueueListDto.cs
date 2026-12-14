using keymaster.Data.Models;
using keymaster.Repositories.NotificationJobs.Dtos;

namespace keymaster.Managers.Mail.Dtos;

/// <summary>Mailkøen eller historikken med antal pr. tilstand og om SMTP er sat op.</summary>
public class MailQueueListDto
{
    public NotificationJobSearchResultDto Result { get; set; } = new();
    public Dictionary<NotificationJobState, int> Counts { get; set; } = [];
    public bool IsConfigured { get; set; }
}
