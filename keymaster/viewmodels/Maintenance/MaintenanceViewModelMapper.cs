using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Alarms;
using keymaster.Managers.Alarms.Dtos;
using keymaster.Repositories.MaintenanceWindows.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.Maintenance;

public static class MaintenanceViewModelMapper
{
    public static IndexMaintenanceViewModel ToIndexMaintenanceViewModel(this MaintenanceListDto list, bool canManage)
    {
        var items = list.Windows.Select(x => x.ToItem(list.Now, canManage)).ToList();
        return new IndexMaintenanceViewModel
        {
            CanManage = canManage,
            Open = [.. items.Where(x => x.IsOpen).OrderBy(x => x.StartAt)],
            Ended = [.. items.Where(x => !x.IsOpen).OrderByDescending(x => x.EndAt)]
        };
    }

    private static MaintenanceWindowItemViewModel ToItem(this MaintenanceWindowDto window, DateTime now, bool canManage)
    {
        var start = window.StartAt.AsUtc();
        var end = window.EndAt.AsUtc();
        // Et aflyst vindue har slut = start og er derfor aldrig aktivt.
        var cancelled = window.EndedEarlyAt is not null && end <= start;
        var (state, tone) = cancelled ? ("Aflyst", "gray")
            : now < start ? ("Planlagt", "blue")
            : now < end ? ("Aktiv", "amber")
            : window.EndedEarlyAt is not null ? ("Afsluttet før tid", "gray")
            : ("Afsluttet", "gray");
        return new MaintenanceWindowItemViewModel
        {
            Id = window.Id,
            ScopeText = AlarmManager.ScopeText(window.Scope, window.Environment, window.ServiceName, window.ServiceEnvironment),
            StateText = state,
            StateTone = tone,
            StartAt = start,
            EndAt = end,
            Reason = window.Reason,
            CreatedBy = window.CreatedBy,
            EndedEarlyAt = window.EndedEarlyAt?.AsUtc(),
            EndedEarlyBy = window.EndedEarlyBy,
            IsOpen = !cancelled && now < end,
            IsPlanned = !cancelled && now < start,
            CanEnd = canManage && !cancelled && now < end
        };
    }

    /// <summary>Et nyt vindue starter nu (rundet ned til hele minutter) og varer en time.</summary>
    public static CreateMaintenanceViewModel ToCreateMaintenanceViewModel(DateTime localNow, Guid? serviceId, bool canChooseAll)
    {
        var start = new DateTime(localNow.Year, localNow.Month, localNow.Day, localNow.Hour, localNow.Minute, 0, DateTimeKind.Unspecified);
        return new CreateMaintenanceViewModel
        {
            Scope = AlarmScope.Service,
            ServiceId = serviceId,
            StartLocal = start,
            EndLocal = start.AddHours(1),
            CanChooseAll = canChooseAll
        };
    }

    public static void FillOptions(this CreateMaintenanceViewModel model, ServiceAccessDto access, List<ServiceSummaryDto> services, string timeZoneId)
    {
        model.CanChooseAll = access.AllServices;
        model.TimeZoneText = timeZoneId;
        model.EnvironmentOptions = [.. Enum.GetValues<ServiceEnvironment>()
            .Where(x => access.AllServices || access.Environments.Contains(x))
            .Select(x => new FilterOptionViewModel { Value = x.ToString(), Text = x.GetDisplayName(), Selected = x == model.Environment })];
        model.ServiceOptions = [.. services.Select(x => new FilterOptionViewModel
        {
            Value = x.Id.ToString(),
            Text = $"{x.Name} ({x.Environment.GetDisplayName()})",
            Selected = x.Id == model.ServiceId
        })];
    }

    public static CreateMaintenanceWindowDto ToCreateMaintenanceWindowDto(
        this CreateMaintenanceViewModel model, DateTime startUtc, DateTime endUtc, string createdBy, Guid? createdById) => new()
    {
        Scope = model.Scope,
        Environment = model.Scope == AlarmScope.Environment ? model.Environment : null,
        ServiceId = model.Scope == AlarmScope.Service ? model.ServiceId : null,
        StartAt = startUtc,
        EndAt = endUtc,
        Reason = model.Reason,
        CreatedBy = createdBy,
        CreatedById = createdById
    };
}
