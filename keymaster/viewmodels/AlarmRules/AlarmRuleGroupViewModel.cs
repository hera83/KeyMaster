namespace keymaster.ViewModels.AlarmRules;

/// <summary>Reglerne for én hændelsestype: standardreglen først, derefter miljøer og services.</summary>
public class AlarmRuleGroupViewModel
{
    public string EventType { get; set; } = string.Empty;
    public string EventTypeText { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<AlarmRuleListItemViewModel> Rules { get; set; } = [];
}
