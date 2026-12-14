using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Incidents;
using keymaster.Managers.Incidents.Dtos;
using keymaster.Repositories.Incidents.Dtos;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Alarms;

public static class AlarmsViewModelMapper
{
    /// <summary>Statusfiltrene på siden Alarmer. Standard er aktive (åbne og kvitterede).</summary>
    public const string ActiveFilter = "active";
    public const string OpenFilter = "open";
    public const string AcknowledgedFilter = "acknowledged";
    public const string ResolvedFilter = "resolved";
    public const string AllFilter = "all";

    private static readonly (string Value, string Text)[] StatusFilters =
    [
        (ActiveFilter, "Aktive (åbne og kvitterede)"),
        (OpenFilter, "Åbne"),
        (AcknowledgedFilter, "Kvitterede"),
        (ResolvedFilter, "Løste"),
        (AllFilter, "Alle")
    ];

    public static string NormalizeStatus(string? status) =>
        StatusFilters.Any(x => x.Value == status) ? status! : ActiveFilter;

    public static SearchIncidentsDto ToSearchIncidentsDto(string? q, string status, AlarmEventType? eventType, ServiceEnvironment? environment, int page, int pageSize) => new()
    {
        Text = string.IsNullOrWhiteSpace(q) ? null : q.Trim(),
        Statuses = status switch
        {
            OpenFilter => [IncidentStatus.Open],
            AcknowledgedFilter => [IncidentStatus.Acknowledged],
            ResolvedFilter => [IncidentStatus.Resolved],
            AllFilter => null,
            _ => [IncidentStatus.Open, IncidentStatus.Acknowledged]
        },
        EventType = eventType,
        Environment = environment,
        Page = Math.Max(1, page),
        PageSize = pageSize
    };

    public static IndexAlarmsViewModel ToIndexAlarmsViewModel(
        this IncidentListDto list, string? q, string status, AlarmEventType? eventType, ServiceEnvironment? environment, bool canOperate, bool isAdmin) => new()
    {
        Kpis =
        [
            new AlarmKpiViewModel { Label = "Åbne", Value = list.Counts.Open.ToString(), Detail = "Ikke kvitteret", Icon = "alert", Tone = list.Counts.Open > 0 ? "red" : null, StatusFilter = OpenFilter },
            new AlarmKpiViewModel { Label = "Kvitterede", Value = list.Counts.Acknowledged.ToString(), Detail = "Under behandling", Icon = "check", Tone = list.Counts.Acknowledged > 0 ? "amber" : null, StatusFilter = AcknowledgedFilter },
            new AlarmKpiViewModel { Label = "Løste", Value = list.Counts.Resolved.ToString(), Detail = $"Seneste {IncidentManager.ResolvedDays} dage", Icon = "shield", Tone = "green", StatusFilter = ResolvedFilter }
        ],
        Items = [.. list.Result.Items.Select(ToListItem)],
        Q = q,
        StatusOptions = [.. StatusFilters.Select(x => Option(x.Value, x.Text, x.Value == status))],
        EventTypeOptions = [.. Enum.GetValues<AlarmEventType>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == eventType))],
        EnvironmentOptions = [.. Enum.GetValues<ServiceEnvironment>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == environment))],
        HasFilter = !string.IsNullOrWhiteSpace(q) || status != ActiveFilter || eventType is not null || environment is not null,
        Page = list.Result.Page,
        PageSize = list.Result.PageSize,
        TotalCount = list.Result.TotalCount,
        CanOperate = canOperate,
        IsAdmin = isAdmin
    };

    private static IncidentListItemViewModel ToListItem(IncidentDto dto) => new()
    {
        Id = dto.Id,
        NumberText = NumberText(dto.Number),
        Title = dto.Title,
        Summary = dto.Summary,
        ServiceName = dto.ServiceName,
        EnvironmentText = dto.Environment?.GetDisplayName(),
        EventTypeText = dto.EventType.GetDisplayName(),
        PriorityText = dto.Priority.GetDisplayName(),
        PriorityTone = PriorityTone(dto.Priority),
        StatusText = dto.Status.GetDisplayName(),
        StatusTone = StatusTone(dto.Status),
        InMaintenance = dto.InMaintenance && dto.IsActive,
        OpenedAt = dto.OpenedAt.AsUtc(),
        ResolvedAt = dto.ResolvedAt.AsUtc()
    };

    public static DetailsAlarmsViewModel ToDetailsAlarmsViewModel(this IncidentDetailsDto details, bool canOperate)
    {
        var dto = details.Incident;
        return new DetailsAlarmsViewModel
        {
            Id = dto.Id,
            NumberText = NumberText(dto.Number),
            Title = dto.Title,
            Summary = dto.Summary,
            ServiceId = dto.ServiceId,
            ServiceText = dto.ServiceName is null ? "KeyMaster" : $"{dto.ServiceName} ({dto.Environment?.GetDisplayName()})",
            EventTypeText = dto.EventType.GetDisplayName(),
            EventTypeDescription = dto.EventType.GetDisplayDescription(),
            PriorityText = dto.Priority.GetDisplayName(),
            PriorityTone = PriorityTone(dto.Priority),
            StatusText = dto.Status.GetDisplayName(),
            StatusTone = StatusTone(dto.Status),
            IsOpen = dto.Status == IncidentStatus.Open,
            IsActive = dto.IsActive,
            InMaintenance = dto.InMaintenance && dto.IsActive,
            OpenedAt = dto.OpenedAt.AsUtc(),
            AcknowledgedAt = dto.AcknowledgedAt.AsUtc(),
            AcknowledgedBy = dto.AcknowledgedBy,
            ResolvedAt = dto.ResolvedAt.AsUtc(),
            EscalatedAt = dto.EscalatedAt.AsUtc(),
            EndpointsText = string.Join(", ", dto.Endpoints.Where(x => x.State == IncidentEndpointState.Failing).Select(x => x.Interface.GetDisplayName())),
            Endpoints = [.. dto.Endpoints.Select(x => new IncidentEndpointViewModel
            {
                InterfaceText = x.Interface.GetDisplayName(),
                StateText = x.State.GetDisplayName(),
                StateTone = x.State switch
                {
                    IncidentEndpointState.Failing => "red",
                    IncidentEndpointState.Recovered => "green",
                    _ => "gray"
                },
                StatusText = x.Status?.GetDisplayName(),
                ReasonText = x.Reason is null or MonitorReason.None ? null : x.Reason.Value.GetDisplayName(),
                Message = x.Message,
                FirstFailedAt = x.FirstFailedAt.AsUtc(),
                RecoveredAt = x.RecoveredAt.AsUtc()
            })],
            Events = [.. details.Events.OrderByDescending(x => x.At).Select(x => new IncidentEventViewModel
            {
                At = x.At.AsUtc(),
                KindText = x.Kind.GetDisplayName(),
                Tone = EventTone(x.Kind),
                Text = x.Text,
                Actor = x.Actor ?? "Overvågningen"
            })],
            Notifications = [.. details.Outbox.Select(x => new IncidentNotificationViewModel
            {
                TypeText = x.Type.GetDisplayName(),
                OccurredAt = x.OccurredAt.AsUtc(),
                StateText = x.ProcessedAt is null ? "I kø" : "Behandlet",
                StateTone = x.ProcessedAt is null ? "amber" : "green",
                Note = x.ProcessedNote
            })],
            CanOperate = canOperate
        };
    }

    public static IncidentNoteDto ToIncidentNoteDto(string? text, string actor, Guid? actorId) => new()
    {
        Text = text,
        Actor = actor,
        ActorId = actorId
    };

    public static string NumberText(int number) => $"I-{number}";

    public static string PriorityTone(AlarmPriority priority) => priority switch
    {
        AlarmPriority.Critical => "red",
        AlarmPriority.Warning => "amber",
        _ => "blue"
    };

    public static string StatusTone(IncidentStatus status) => status switch
    {
        IncidentStatus.Open => "red",
        IncidentStatus.Acknowledged => "amber",
        _ => "green"
    };

    private static string EventTone(IncidentEventKind kind) => kind switch
    {
        IncidentEventKind.Opened or IncidentEventKind.EndpointFailed or IncidentEventKind.Escalated => "red",
        IncidentEventKind.EndpointRecovered or IncidentEventKind.Resolved => "green",
        IncidentEventKind.Acknowledged or IncidentEventKind.Maintenance or IncidentEventKind.EndpointNotMonitored => "amber",
        _ => string.Empty
    };

    private static FilterOptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
