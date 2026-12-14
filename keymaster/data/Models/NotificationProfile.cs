namespace keymaster.Data.Models;

/// <summary>
/// Mailreglerne for nøgler: påmindelser før udløb, mail ved udløb, fornyelse og tilbagekaldelse, modtagere og eskalering.
/// Den globale regel findes altid (seedes). En service eller en nøgle kan overskrive den med sin egen række. Uden en række
/// arver servicen den globale regel, og nøglen servicens (eller den globale). Den mest specifikke række gælder helt, også
/// når den er slået fra. ScopeKey er unik, så der højst er én regel pr. scope.
/// </summary>
public class NotificationProfile : EntityBase
{
    public NotificationProfileScope Scope { get; set; }

    /// <summary>Servicen, når Scope er Service.</summary>
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>Nøglen (KeyMasters kopi), når Scope er Key.</summary>
    public Guid? RemoteKeyId { get; set; }
    public RemoteKey? RemoteKey { get; set; }

    /// <summary>"global", "service:{id}" eller "key:{id}".</summary>
    public string ScopeKey { get; set; } = string.Empty;

    /// <summary>False: ingen mails om nøglerne i scopet (påmindelser, udløb, fornyelse og tilbagekaldelse).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Påmindelser i dage før udløb, adskilt af komma og sorteret faldende, fx "30,14,7,1". Tom: ingen påmindelser.</summary>
    public string ReminderDays { get; set; } = string.Empty;

    public bool NotifyOnExpiry { get; set; } = true;
    public bool NotifyOnRenewal { get; set; }
    public bool NotifyOnRevocation { get; set; }

    /// <summary>Nøglens ejer (nøglens e-mail, ellers forbrugerens primære e-mail).</summary>
    public bool NotifyOwner { get; set; } = true;

    /// <summary>Sekundær ansvarlig (nøglens sekundære e-mail, ellers forbrugerens).</summary>
    public bool NotifySecondary { get; set; }

    /// <summary>Servicens ansvarlige (servicens e-mail).</summary>
    public bool NotifyServiceOwner { get; set; }

    /// <summary>Driftsteamet (OperationsRecipients på den globale regel).</summary>
    public bool NotifyOperations { get; set; }

    /// <summary>Fra dette antal dage før udløb (og ved udløb) får serviceansvarlig og driftsteamet også mailen. Null: ingen eskalering.</summary>
    public int? EscalationDays { get; set; }

    /// <summary>Ekstra modtagere adskilt af "; ".</summary>
    public string? ExtraRecipients { get; set; }

    /// <summary>Driftsteamets e-mails adskilt af "; ". Kun på den globale regel. Bruges også til hændelser uden modtagere i alarmreglen.</summary>
    public string? OperationsRecipients { get; set; }

    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
