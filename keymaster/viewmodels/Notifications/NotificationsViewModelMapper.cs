using System.Globalization;
using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Infrastructure.Time;
using keymaster.Managers.Mail.Dtos;
using keymaster.Repositories.NotificationJobs.Dtos;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Notifications;

public static class NotificationsViewModelMapper
{
    /// <summary>Tilstandene i mailkøen: alt, der endnu ikke er sendt, fejlet som testmail eller annulleret.</summary>
    public static readonly NotificationJobState[] QueueStates =
        [NotificationJobState.Scheduled, NotificationJobState.Sending, NotificationJobState.Retrying, NotificationJobState.DeadLetter];

    public static NotificationJobState? ParseState(string? state, IReadOnlyCollection<NotificationJobState> allowed) =>
        Enum.TryParse<NotificationJobState>(state, ignoreCase: false, out var value) && allowed.Contains(value) ? value : null;

    public static SearchNotificationJobsDto ToQueueSearchDto(string? q, NotificationJobState? state, int page, int pageSize) => new()
    {
        Text = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
        States = state is { } value ? [value] : [.. QueueStates],
        OrderByDue = true,
        Page = Math.Max(1, page),
        PageSize = pageSize
    };

    public static SearchNotificationJobsDto ToHistorySearchDto(
        string? q, NotificationJobState? state, DateOnly? from, DateOnly? to, int page, int pageSize, DisplayTimeZone timeZone) => new()
    {
        Text = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
        States = state is { } value ? [value] : [],
        FromUtc = from is null ? null : timeZone.ToUtc(from.Value.ToDateTime(TimeOnly.MinValue)),
        ToUtc = to is null ? null : timeZone.EndOfDayUtc(to.Value),
        OrderByDue = false,
        Page = Math.Max(1, page),
        PageSize = pageSize
    };

    public static IndexNotificationsViewModel ToIndexNotificationsViewModel(this MailQueueListDto list, string? q, NotificationJobState? state, bool isAdmin) => new()
    {
        Items = [.. list.Result.Items.Select(ToListItem)],
        Kpis =
        [
            Kpi("Venter", list.Counts, NotificationJobState.Scheduled, "Planlagt til afsendelse", "clock", null),
            Kpi("Sendes", list.Counts, NotificationJobState.Sending, "Claimet af mailkøen lige nu", "loader", null),
            Kpi("Genforsøg", list.Counts, NotificationJobState.Retrying, "Midlertidig fejl, prøves igen", "refresh", "amber"),
            Kpi("Opgivet", list.Counts, NotificationJobState.DeadLetter, "Kræver handling", "alert", "red")
        ],
        Q = q,
        State = state?.ToString(),
        StateOptions = [.. QueueStates.Select(x => Option(x.ToString(), x.GetDisplayName(), x == state))],
        HasFilter = !string.IsNullOrWhiteSpace(q) || state is not null,
        IsConfigured = list.IsConfigured,
        IsAdmin = isAdmin,
        Page = list.Result.Page,
        PageSize = list.Result.PageSize,
        TotalCount = list.Result.TotalCount
    };

    public static HistoryNotificationsViewModel ToHistoryNotificationsViewModel(
        this MailQueueListDto list, string? q, NotificationJobState? state, DateOnly? from, DateOnly? to) => new()
    {
        Items = [.. list.Result.Items.Select(ToListItem)],
        Q = q,
        State = state?.ToString(),
        StateOptions = [.. Enum.GetValues<NotificationJobState>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == state))],
        From = from,
        To = to,
        HasFilter = !string.IsNullOrWhiteSpace(q) || state is not null || from is not null || to is not null,
        Page = list.Result.Page,
        PageSize = list.Result.PageSize,
        TotalCount = list.Result.TotalCount
    };

    public static DetailsNotificationsViewModel ToDetailsNotificationsViewModel(this NotificationJobDetailsDto details, bool canOperate) => new()
    {
        Id = details.Job.Id,
        Recipient = details.Job.Recipient,
        Subject = details.Job.Subject,
        SourceText = details.Job.Source.GetDisplayName(),
        TemplateText = $"{details.Job.TemplateType.GetDisplayName()} (version {details.Job.TemplateVersion})",
        ServiceId = details.Job.ServiceId,
        ServiceText = ServiceText(details.Job),
        StateText = details.Job.State.GetDisplayName(),
        StateTone = StateTone(details.Job.State),
        AttemptsText = $"{details.Job.Attempts} af {details.Job.MaxAttempts}",
        CreatedAt = details.Job.CreatedAt,
        DueAt = details.Job.DueAt,
        NextAttemptAt = details.Job.State is NotificationJobState.Scheduled or NotificationJobState.Retrying ? details.Job.NextAttemptAt : null,
        SentAt = details.Job.SentAt,
        MessageId = details.Job.MessageId,
        ErrorCode = details.Job.ErrorCode,
        LastError = details.Job.LastError,
        TextBody = details.TextBody,
        Attempts = [.. details.Attempts.Select(x => new NotificationAttemptViewModel
        {
            Number = x.Number,
            StartedAt = x.StartedAt,
            DurationText = $"{x.DurationMs.ToString(CultureInfo.InvariantCulture)} ms",
            OutcomeText = x.Outcome.GetDisplayName(),
            OutcomeTone = x.Outcome switch
            {
                NotificationAttemptOutcome.Sent => "green",
                NotificationAttemptOutcome.TransientFailure => "amber",
                _ => "red"
            },
            ErrorCode = x.ErrorCode,
            SmtpStatusText = x.SmtpStatusCode?.ToString(CultureInfo.InvariantCulture),
            Message = x.Message,
            Actor = x.Actor ?? "Mailkøen"
        })],
        CanRetry = canOperate && details.Job.State is NotificationJobState.Retrying or NotificationJobState.DeadLetter or NotificationJobState.Failed,
        CanCancel = canOperate && details.Job.State is NotificationJobState.Scheduled or NotificationJobState.Retrying or NotificationJobState.DeadLetter
    };

    public static string StateTone(NotificationJobState state) => state switch
    {
        NotificationJobState.Sent => "green",
        NotificationJobState.Retrying => "amber",
        NotificationJobState.Failed or NotificationJobState.DeadLetter => "red",
        NotificationJobState.Cancelled => "gray",
        _ => "blue"
    };

    private static NotificationListItemViewModel ToListItem(NotificationJobDto job) => new()
    {
        Id = job.Id,
        Recipient = job.Recipient,
        Subject = job.Subject,
        SourceText = job.Source.GetDisplayName(),
        TemplateText = job.TemplateType.GetDisplayName(),
        ServiceId = job.ServiceId,
        ServiceText = ServiceText(job),
        StateText = job.State.GetDisplayName(),
        StateTone = StateTone(job.State),
        AttemptsText = $"{job.Attempts}/{job.MaxAttempts}",
        DueAt = job.DueAt,
        NextAttemptAt = job.State is NotificationJobState.Scheduled or NotificationJobState.Retrying ? job.NextAttemptAt : null,
        SentAt = job.SentAt,
        CreatedAt = job.CreatedAt,
        ErrorCode = job.ErrorCode,
        LastError = job.LastError
    };

    private static string ServiceText(NotificationJobDto job) =>
        job.ServiceName is null ? "KeyMaster" : $"{job.ServiceName} ({job.ServiceEnvironment?.GetDisplayName()})";

    private static MailKpiViewModel Kpi(string label, Dictionary<NotificationJobState, int> counts, NotificationJobState state, string detail, string icon, string? tone)
    {
        var count = counts.GetValueOrDefault(state);
        return new MailKpiViewModel
        {
            Label = label,
            Value = count.ToString(CultureInfo.InvariantCulture),
            Detail = detail,
            Icon = icon,
            Tone = count > 0 ? tone : null,
            State = state.ToString()
        };
    }

    private static FilterOptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
