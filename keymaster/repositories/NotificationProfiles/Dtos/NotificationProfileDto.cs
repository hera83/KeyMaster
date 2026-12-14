using keymaster.Data.Models;

namespace keymaster.Repositories.NotificationProfiles.Dtos;

/// <summary>En mailregel for nøgler (global, for en service eller for en nøgle).</summary>
public class NotificationProfileDto
{
    public Guid Id { get; set; }
    public NotificationProfileScope Scope { get; set; }
    public Guid? ServiceId { get; set; }
    public Guid? RemoteKeyId { get; set; }
    public string ScopeKey { get; set; } = string.Empty;
    public bool Enabled { get; set; }

    /// <summary>Dagene før udløb, sorteret faldende.</summary>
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
    public string? OperationsRecipients { get; set; }
    public Guid ConcurrencyStamp { get; set; }

    /// <summary>Servicen, reglen handler om: servicens egen eller nøglens service. Null for den globale regel.</summary>
    public Guid? ScopeServiceId { get; set; }
    public string? ScopeServiceName { get; set; }
    public ServiceEnvironment? ScopeServiceEnvironment { get; set; }

    /// <summary>Nøglens navn for en nøgleregel.</summary>
    public string? ScopeKeyName { get; set; }

    public DateTime UpdatedAt { get; set; }
}
