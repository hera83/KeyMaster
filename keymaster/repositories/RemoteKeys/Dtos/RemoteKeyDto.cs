using keymaster.Data.Models;

namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>KeyMasters kopi af en nøgle på en service. Indeholder kun preview, aldrig nøglen.</summary>
public class RemoteKeyDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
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
    public DateTime LastSeenAt { get; set; }
    public RemoteKeyState State { get; set; }
    public DateTime? RemovedAt { get; set; }
    public int ExpiryRevision { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
