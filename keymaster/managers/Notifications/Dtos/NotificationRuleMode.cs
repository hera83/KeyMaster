using System.ComponentModel.DataAnnotations;

namespace keymaster.Managers.Notifications.Dtos;

/// <summary>Regeltilstanden for en service eller en nøgle.</summary>
public enum NotificationRuleMode
{
    /// <summary>Ingen egen regel: nøglen bruger servicens regel, og servicen bruger den globale.</summary>
    [Display(Name = "Arv")]
    Inherit,

    /// <summary>Egen regel, der gælder i stedet for den arvede.</summary>
    [Display(Name = "Overskriv")]
    Override,

    /// <summary>Ingen mails om nøglerne (påmindelser, fornyelse og tilbagekaldelse).</summary>
    [Display(Name = "Slået fra")]
    Disabled
}
