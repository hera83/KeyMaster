using System.ComponentModel.DataAnnotations;
using keymaster.Managers.Notifications.Dtos;

namespace keymaster.ViewModels.Shared;

/// <summary>
/// Felterne i en mailregel for nøgler. Bruges af fanen Regler under Notifikationer (den globale regel) og af siderne
/// Mailregler på en service og en nøgle (partial _NotificationRuleFields med prefix Form).
/// </summary>
public class NotificationRuleFormViewModel
{
    [Display(Name = "Regeltilstand")]
    public NotificationRuleMode Mode { get; set; } = NotificationRuleMode.Override;

    [StringLength(100, ErrorMessage = "Påmindelserne må højst fylde {1} tegn.")]
    [Display(Name = "Påmindelser (dage før udløb, kommaadskilt)")]
    public string? ReminderDays { get; set; }

    [Display(Name = "Ved udløb")]
    public bool NotifyOnExpiry { get; set; }

    [Display(Name = "Ved fornyelse")]
    public bool NotifyOnRenewal { get; set; }

    [Display(Name = "Ved tilbagekaldelse")]
    public bool NotifyOnRevocation { get; set; }

    [Display(Name = "Nøglens ejer")]
    public bool NotifyOwner { get; set; }

    [Display(Name = "Sekundær ansvarlig")]
    public bool NotifySecondary { get; set; }

    [Display(Name = "Serviceansvarlig")]
    public bool NotifyServiceOwner { get; set; }

    [Display(Name = "Driftsteam")]
    public bool NotifyOperations { get; set; }

    [Range(1, 365, ErrorMessage = "Eskaleringen skal være fra {1} til {2} dage før udløb.")]
    [Display(Name = "Eskalér fra (dage før udløb)")]
    public int? EscalationDays { get; set; }

    [StringLength(1000, ErrorMessage = "Adresserne må højst fylde {1} tegn.")]
    [Display(Name = "Ekstra modtagere")]
    public string? ExtraRecipients { get; set; }

    [StringLength(1000, ErrorMessage = "Adresserne må højst fylde {1} tegn.")]
    [Display(Name = "Driftsteamets e-mailadresser")]
    public string? OperationsRecipients { get; set; }

    /// <summary>Stemplet på scopets egen regel, eller null, når scopet arver.</summary>
    public Guid? ConcurrencyStamp { get; set; }

    // Kun til visning. Fyldes igen, når formularen vises efter en fejl.
    public bool IsGlobal { get; set; }
    public bool CanEdit { get; set; }

    /// <summary>Hvor reglen arves fra ("standarden for alle nøgler" eller "servicens regel").</summary>
    public string? InheritedFrom { get; set; }

    /// <summary>Den arvede regel i én sætning.</summary>
    public string? InheritedSummary { get; set; }

    /// <summary>Driftsteamets adresser fra den globale regel (vises på service og nøgle).</summary>
    public string? OperationsText { get; set; }
}
