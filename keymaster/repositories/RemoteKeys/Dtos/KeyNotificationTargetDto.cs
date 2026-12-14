using keymaster.Data.Models;

namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>En nøgle med det, notifikationerne skal bruge: udløb, revision, modtagere og servicens synkronisering.</summary>
public class KeyNotificationTargetDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public RemoteKeyState State { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int ExpiryRevision { get; set; }
    public DateTime? RevokedAt { get; set; }
    public bool IsSystemKey { get; set; }

    /// <summary>Nøglens ansvarlige (contactName på servicen).</summary>
    public string? ContactName { get; set; }

    public string? OwnerEmail { get; set; }
    public string? SecondaryEmail { get; set; }

    public string? ConsumerName { get; set; }
    public string? ConsumerOwnerName { get; set; }
    public string? ConsumerPrimaryEmail { get; set; }
    public string? ConsumerSecondaryEmail { get; set; }

    public string ServiceName { get; set; } = string.Empty;
    public ServiceEnvironment ServiceEnvironment { get; set; }
    public ServiceStatus ServiceStatus { get; set; }
    public string? ServiceOwnerEmail { get; set; }

    /// <summary>Seneste synkronisering fejlede, så udløbet er det sidst kendte.</summary>
    public bool KeysStale { get; set; }
    public DateTime? KeysSyncedAt { get; set; }
}
