namespace keymaster.Repositories.NotificationProfiles.Dtos;

/// <summary>Felterne i en mailregel. Manageren har valideret og normaliseret dem.</summary>
public class SaveNotificationProfileDto
{
    public bool Enabled { get; set; } = true;
    public List<int> ReminderDays { get; set; } = [];
    public bool NotifyOnExpiry { get; set; }
    public bool NotifyOnRenewal { get; set; }
    public bool NotifyOnRevocation { get; set; }
    public bool NotifyOwner { get; set; }
    public bool NotifySecondary { get; set; }
    public bool NotifyServiceOwner { get; set; }
    public bool NotifyOperations { get; set; }
    public int? EscalationDays { get; set; }
    public string? ExtraRecipients { get; set; }

    /// <summary>Kun den globale regel. Ignoreres for services og nøgler.</summary>
    public string? OperationsRecipients { get; set; }
}
