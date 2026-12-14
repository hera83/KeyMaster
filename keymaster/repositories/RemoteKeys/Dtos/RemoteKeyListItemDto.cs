using keymaster.Data.Models;

namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>En nøgle på listen med servicen, forbrugeren og de lokale oplysninger. Kun preview, aldrig nøglen.</summary>
public class RemoteKeyListItemDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public ServiceEnvironment ServiceEnvironment { get; set; }
    public ServiceStatus ServiceStatus { get; set; }
    public bool ServiceKeysStale { get; set; }
    public DateTime? ServiceKeysSyncedAt { get; set; }
    public Guid RemoteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string? ContactName { get; set; }
    public string? ContactNote { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public RemoteKeyState State { get; set; }
    public Guid? ConsumerId { get; set; }
    public string? ConsumerName { get; set; }
    public bool IsSystemKey { get; set; }
    public KeyPendingOperation? PendingOperation { get; set; }
    public DateTime? RevokedAt { get; set; }

    /// <summary>Beregnet efter forespørgslen (RemoteKeyMapper.StatusOf).</summary>
    public KeyStatus Status { get; set; }
}
