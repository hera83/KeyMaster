namespace keymaster.ViewModels.AlarmRules;

/// <summary>En regel i listen.</summary>
public class AlarmRuleListItemViewModel
{
    public Guid Id { get; set; }
    public string ScopeText { get; set; } = string.Empty;

    /// <summary>Standardreglen for alle services. Den kan rettes, men ikke slettes.</summary>
    public bool IsDefault { get; set; }

    public string PriorityText { get; set; } = string.Empty;
    public string PriorityTone { get; set; } = "gray";
    public bool Enabled { get; set; }
    public string ThresholdText { get; set; } = string.Empty;
    public string EscalationText { get; set; } = string.Empty;
    public string RecipientsText { get; set; } = string.Empty;
}
