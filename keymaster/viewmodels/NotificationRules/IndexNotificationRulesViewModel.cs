using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.NotificationRules;

/// <summary>Fanen Regler: standarden for alle nøgler og de services og nøgler, der har deres egen regel.</summary>
public class IndexNotificationRulesViewModel
{
    public NotificationRuleFormViewModel Form { get; set; } = new();
    public List<NotificationRuleOverrideViewModel> Overrides { get; set; } = [];
    public bool IsAdmin { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
