using keymaster.Data.Models;
using keymaster.Repositories.NotificationProfiles.Dtos;

namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Mailreglen for et scope: den egne regel, hvis der er en, og den regel, scopet ellers arver.</summary>
public class NotificationRuleViewDto
{
    public NotificationProfileScope Scope { get; set; }
    public Guid? ScopeId { get; set; }

    /// <summary>Scopets egen regel, eller null, når scopet arver.</summary>
    public NotificationProfileDto? Own { get; set; }

    /// <summary>Den regel, scopet arver (servicens eller den globale). Null for den globale regel.</summary>
    public NotificationProfileDto? Inherited { get; set; }

    public NotificationRuleMode Mode => Own is null ? NotificationRuleMode.Inherit : Own.Enabled ? NotificationRuleMode.Override : NotificationRuleMode.Disabled;

    /// <summary>Den regel, der gælder nu.</summary>
    public NotificationProfileDto Effective => Own ?? Inherited ?? throw new InvalidOperationException("Den globale regel mangler.");

    /// <summary>Driftsteamets adresser fra den globale regel.</summary>
    public List<string> OperationsRecipients { get; set; } = [];
}
