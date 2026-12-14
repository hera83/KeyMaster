namespace keymaster.Data.Models;

/// <summary>
/// KeyMasters kopi af en nøgle på en services KeyController. Kopien er kun en læsemodel: KeyController er altid kilden.
/// Rækken slettes aldrig af synkroniseringen. En nøgle, der mangler i et komplet svar, får tilstanden Removed.
/// Felterne under "Lokalt" ejes af KeyMaster og overskrives aldrig af synkroniseringen.
/// </summary>
public class RemoteKey : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }

    /// <summary>Nøglens id på servicen. Unik sammen med ServiceId.</summary>
    public Guid RemoteId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? RolledOverAt { get; set; }
    public DateTime RemoteCreatedAt { get; set; }
    public DateTime RemoteUpdatedAt { get; set; }

    // Lokalt
    /// <summary>Seneste synkronisering, hvor nøglen var med i svaret.</summary>
    public DateTime LastSeenAt { get; set; }

    public RemoteKeyState State { get; set; } = RemoteKeyState.Present;

    /// <summary>Hvornår nøglen manglede i et komplet svar første gang, eller null.</summary>
    public DateTime? RemovedAt { get; set; }

    /// <summary>Tælles op, hver gang udløbet ændres. Udløbsadviseringer (step 14) sendes pr. revision, så de ikke gentages.</summary>
    public int ExpiryRevision { get; set; }

    /// <summary>KeyMasters egne oplysninger om nøglen (forbruger, e-mails, noter), eller null.</summary>
    public KeyMetadataEntry? Metadata { get; set; }
}
