using keymaster.Data.Models;

namespace keymaster.ViewModels.NotificationRules;

/// <summary>En service eller nøgle med sin egen mailregel.</summary>
public class NotificationRuleOverrideViewModel
{
    public NotificationProfileScope Scope { get; set; }
    public string ScopeText { get; set; } = string.Empty;
    public Guid? ServiceId { get; set; }
    public Guid? KeyId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string EnvironmentText { get; set; } = string.Empty;
    public string? KeyName { get; set; }
    public string ModeText { get; set; } = string.Empty;
    public string ModeTone { get; set; } = "gray";
    public string Summary { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}
