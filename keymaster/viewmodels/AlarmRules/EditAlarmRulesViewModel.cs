namespace keymaster.ViewModels.AlarmRules;

/// <summary>Ret en regel. Hændelse og scope kan ikke ændres.</summary>
public class EditAlarmRulesViewModel : AlarmRuleFormViewModel
{
    public Guid Id { get; set; }
    public Guid ConcurrencyStamp { get; set; }
    public string EventTypeText { get; set; } = string.Empty;
    public string ScopeText { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}
