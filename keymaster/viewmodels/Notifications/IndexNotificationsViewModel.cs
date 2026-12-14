using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Notifications;

/// <summary>Mailkøen: mails, der venter, sendes, prøves igen eller er opgivet.</summary>
public class IndexNotificationsViewModel
{
    public List<NotificationListItemViewModel> Items { get; set; } = [];
    public List<MailKpiViewModel> Kpis { get; set; } = [];
    public string? Q { get; set; }
    public string? State { get; set; }
    public List<FilterOptionViewModel> StateOptions { get; set; } = [];
    public bool HasFilter { get; set; }
    public bool IsConfigured { get; set; }
    public bool IsAdmin { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}
