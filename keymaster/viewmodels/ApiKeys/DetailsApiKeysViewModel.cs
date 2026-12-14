namespace keymaster.ViewModels.ApiKeys;

/// <summary>Nøgledetaljer: servicens felter, KeyMasters egne felter, status og handlingerne.</summary>
public class DetailsApiKeysViewModel
{
    public Guid Id { get; set; }
    public long ExpectedVersion { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public Guid RemoteId { get; set; }
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string EnvironmentText { get; set; } = string.Empty;
    public Guid? ConsumerId { get; set; }
    public string? ConsumerName { get; set; }
    public string? OwnerName { get; set; }
    public string? Purpose { get; set; }
    public string? OwnerEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Notes { get; set; }
    public string ExpiryText { get; set; } = string.Empty;
    public string? ExpiryTone { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public string StatusDescription { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSystemKey { get; set; }
    public DateTime RemoteCreatedAt { get; set; }
    public DateTime RemoteUpdatedAt { get; set; }
    public DateTime? RolledOverAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime? RemovedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? OutcomeNote { get; set; }
    public bool PendingRollover { get; set; }
    public string ContractText { get; set; } = string.Empty;
    public string PermissionsText { get; set; } = string.Empty;

    /// <summary>Hvorfor nøglen ikke kan ændres på servicen, eller null.</summary>
    public string? BlockedReason { get; set; }

    /// <summary>Rollen må ændre nøgler.</summary>
    public bool CanManage { get; set; }

    public bool CanEdit { get; set; }
    public bool CanRenew { get; set; }
    public bool CanDeactivate { get; set; }
    public bool CanReactivate { get; set; }
    public bool CanRotate { get; set; }
    public bool CanRevoke { get; set; }

    /// <summary>Synkronisér servicen er muligt (rollen og servicens status), fx for at afstemme en rotation med ukendt udfald.</summary>
    public bool CanSync { get; set; }
}
