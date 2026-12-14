using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Notifications;

/// <summary>Historikken: alle mails, nyeste først, med filter på tekst, tilstand og datoer.</summary>
public class HistoryNotificationsViewModel
{
    public List<NotificationListItemViewModel> Items { get; set; } = [];
    public string? Q { get; set; }
    public string? State { get; set; }
    public List<FilterOptionViewModel> StateOptions { get; set; } = [];
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public bool HasFilter { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}
