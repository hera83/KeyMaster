using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Notifications.Dtos;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.NotificationRules;

public static class NotificationRulesViewModelMapper
{
    public static IndexNotificationRulesViewModel ToIndexNotificationRulesViewModel(
        this NotificationRulesOverviewDto overview, NotificationRuleViewDto global, bool isAdmin) => new()
    {
        Form = global.ToNotificationRuleFormViewModel(isAdmin),
        IsAdmin = isAdmin,
        UpdatedAt = overview.Global.UpdatedAt,
        Overrides = overview.Overrides.Select(x => new NotificationRuleOverrideViewModel
        {
            Scope = x.Scope,
            ScopeText = x.Scope == NotificationProfileScope.Key ? "Nøgle" : "Service",
            ServiceId = x.ScopeServiceId,
            KeyId = x.RemoteKeyId,
            ServiceName = x.ScopeServiceName ?? "–",
            EnvironmentText = x.ScopeServiceEnvironment?.GetDisplayName() ?? string.Empty,
            KeyName = x.ScopeKeyName,
            ModeText = (x.Enabled ? NotificationRuleMode.Override : NotificationRuleMode.Disabled).GetDisplayName(),
            ModeTone = x.Enabled ? "blue" : "gray",
            Summary = NotificationRuleViewModelMapper.Summary(x),
            UpdatedAt = x.UpdatedAt
        }).ToList()
    };
}
