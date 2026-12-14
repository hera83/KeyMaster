using keymaster.Repositories.NotificationJobs.Dtos;

namespace keymaster.Managers.Dashboard.Dtos;

/// <summary>Mailkøen på dashboardet: antal pr. tilstand og de nyeste mails.</summary>
public class DashboardMailDto
{
    public bool SmtpConfigured { get; set; }

    /// <summary>Planlagt og Sender.</summary>
    public int Queued { get; set; }

    public int Retrying { get; set; }

    /// <summary>Testmails, der fejlede.</summary>
    public int Failed { get; set; }

    public int DeadLetter { get; set; }

    public List<NotificationJobDto> Recent { get; set; } = [];
}
