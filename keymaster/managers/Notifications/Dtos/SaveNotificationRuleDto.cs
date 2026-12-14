namespace keymaster.Managers.Notifications.Dtos;

/// <summary>En mailregel, som brugeren har udfyldt. Manageren validerer og normaliserer felterne.</summary>
public class SaveNotificationRuleDto
{
    /// <summary>Ignoreres for den globale regel, som altid gælder.</summary>
    public NotificationRuleMode Mode { get; set; } = NotificationRuleMode.Override;

    /// <summary>Dage før udløb adskilt af komma, fx "30,14,7,1". Tom: ingen påmindelser før udløbet.</summary>
    public string? ReminderDays { get; set; }

    public bool NotifyOnExpiry { get; set; }
    public bool NotifyOnRenewal { get; set; }
    public bool NotifyOnRevocation { get; set; }
    public bool NotifyOwner { get; set; }
    public bool NotifySecondary { get; set; }
    public bool NotifyServiceOwner { get; set; }
    public bool NotifyOperations { get; set; }

    /// <summary>Fra så mange dage før udløb får serviceansvarlig og driftsteam også påmindelsen. Null: kun ved udløb.</summary>
    public int? EscalationDays { get; set; }

    public string? ExtraRecipients { get; set; }

    /// <summary>Driftsteamets adresser. Kun den globale regel.</summary>
    public string? OperationsRecipients { get; set; }
}
