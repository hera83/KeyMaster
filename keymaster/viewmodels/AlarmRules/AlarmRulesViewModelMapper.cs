using keymaster.Data.Models;
using keymaster.Extensions;
using keymaster.Managers.Alarms;
using keymaster.Repositories.AlarmRules.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.ViewModels.Alarms;
using keymaster.ViewModels.Services;

namespace keymaster.ViewModels.AlarmRules;

public static class AlarmRulesViewModelMapper
{
    public static IndexAlarmRulesViewModel ToIndexAlarmRulesViewModel(this List<AlarmRuleDto> rules) => new()
    {
        Groups = [.. Enum.GetValues<AlarmEventType>().Select(type => new AlarmRuleGroupViewModel
        {
            EventType = type.ToString(),
            EventTypeText = type.GetDisplayName(),
            Description = type.GetDisplayDescription(),
            Rules = [.. rules.Where(x => x.EventType == type).Select(ToListItem)]
        })]
    };

    private static AlarmRuleListItemViewModel ToListItem(AlarmRuleDto rule) => new()
    {
        Id = rule.Id,
        ScopeText = AlarmManager.ScopeText(rule.Scope, rule.Environment, rule.ServiceName, rule.ServiceEnvironment),
        IsDefault = rule.Scope == AlarmScope.All,
        PriorityText = rule.Priority.GetDisplayName(),
        PriorityTone = AlarmsViewModelMapper.PriorityTone(rule.Priority),
        Enabled = rule.Enabled,
        ThresholdText = ThresholdText(rule),
        EscalationText = rule.EscalateAfterMinutes is { } minutes ? $"Efter {minutes} min." : "Ingen",
        RecipientsText = string.IsNullOrWhiteSpace(rule.Recipients) ? "Standardmodtagerne" : rule.Recipients
    };

    public static string ThresholdText(AlarmRuleDto rule) => rule.EventType switch
    {
        AlarmEventType.CertificateExpiring => $"{rule.ThresholdDays} dage før udløb",
        AlarmEventType.McpCatalogChanged => $"Hver ændring · rask efter {rule.RecoveryThreshold} ens kataloger",
        AlarmEventType.MonitoringNotRunning => "90 sekunder uden hjerteslag",
        _ => $"{rule.FailureThreshold} fejl · {rule.RecoveryThreshold} raske"
    };

    /// <summary>En ny regel får standardreglens værdier for typen som udgangspunkt.</summary>
    public static CreateAlarmRulesViewModel ToCreateAlarmRulesViewModel(this AlarmRuleDto template, Guid? serviceId) => new()
    {
        EventType = template.EventType,
        Scope = serviceId is null ? AlarmScope.Environment : AlarmScope.Service,
        ServiceId = serviceId,
        Priority = template.Priority,
        Enabled = true,
        FailureThreshold = template.FailureThreshold,
        RecoveryThreshold = template.RecoveryThreshold,
        EscalateAfterMinutes = template.EscalateAfterMinutes,
        ThresholdDays = template.ThresholdDays
    };

    public static void FillOptions(this CreateAlarmRulesViewModel model, List<ServiceSummaryDto> services)
    {
        model.EventTypeOptions = [.. Enum.GetValues<AlarmEventType>()
            .Where(x => x != AlarmEventType.MonitoringNotRunning)
            .Select(x => Option(x.ToString(), x.GetDisplayName(), x == model.EventType))];
        model.EnvironmentOptions = [.. Enum.GetValues<ServiceEnvironment>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == model.Environment))];
        model.ServiceOptions = [.. services.Select(x => Option(x.Id.ToString(), $"{x.Name} ({x.Environment.GetDisplayName()})", x.Id == model.ServiceId))];
        model.PriorityOptions = PriorityOptions(model.Priority);
    }

    public static EditAlarmRulesViewModel ToEditAlarmRulesViewModel(this AlarmRuleDto rule) => new EditAlarmRulesViewModel
    {
        Id = rule.Id,
        ConcurrencyStamp = rule.ConcurrencyStamp,
        EventType = rule.EventType,
        EventTypeText = rule.EventType.GetDisplayName(),
        ScopeText = AlarmManager.ScopeText(rule.Scope, rule.Environment, rule.ServiceName, rule.ServiceEnvironment),
        IsDefault = rule.Scope == AlarmScope.All,
        Priority = rule.Priority,
        Enabled = rule.Enabled,
        FailureThreshold = rule.FailureThreshold,
        RecoveryThreshold = rule.RecoveryThreshold,
        EscalateAfterMinutes = rule.EscalateAfterMinutes,
        ThresholdDays = rule.ThresholdDays,
        Recipients = rule.Recipients
    }.WithOptions();

    /// <summary>Visningsfelterne igen, når formularen sendes tilbage med fejl.</summary>
    public static EditAlarmRulesViewModel Refill(this EditAlarmRulesViewModel model, AlarmRuleDto rule)
    {
        model.EventType = rule.EventType;
        model.EventTypeText = rule.EventType.GetDisplayName();
        model.ScopeText = AlarmManager.ScopeText(rule.Scope, rule.Environment, rule.ServiceName, rule.ServiceEnvironment);
        model.IsDefault = rule.Scope == AlarmScope.All;
        return model.WithOptions();
    }

    private static EditAlarmRulesViewModel WithOptions(this EditAlarmRulesViewModel model)
    {
        model.PriorityOptions = PriorityOptions(model.Priority);
        return model;
    }

    public static SaveAlarmRuleDto ToSaveAlarmRuleDto(this CreateAlarmRulesViewModel model) => new()
    {
        EventType = model.EventType,
        Scope = model.Scope,
        Environment = model.Scope == AlarmScope.Environment ? model.Environment : null,
        ServiceId = model.Scope == AlarmScope.Service ? model.ServiceId : null,
        Priority = model.Priority,
        Enabled = model.Enabled,
        FailureThreshold = model.FailureThreshold,
        RecoveryThreshold = model.RecoveryThreshold,
        EscalateAfterMinutes = model.EscalateAfterMinutes,
        ThresholdDays = model.ThresholdDays,
        Recipients = model.Recipients
    };

    public static SaveAlarmRuleDto ToSaveAlarmRuleDto(this EditAlarmRulesViewModel model) => new()
    {
        Priority = model.Priority,
        Enabled = model.Enabled,
        FailureThreshold = model.FailureThreshold,
        RecoveryThreshold = model.RecoveryThreshold,
        EscalateAfterMinutes = model.EscalateAfterMinutes,
        ThresholdDays = model.ThresholdDays,
        Recipients = model.Recipients
    };

    private static List<FilterOptionViewModel> PriorityOptions(AlarmPriority selected) =>
        [.. Enum.GetValues<AlarmPriority>().Select(x => Option(x.ToString(), x.GetDisplayName(), x == selected))];

    private static FilterOptionViewModel Option(string value, string text, bool selected) => new() { Value = value, Text = text, Selected = selected };
}
