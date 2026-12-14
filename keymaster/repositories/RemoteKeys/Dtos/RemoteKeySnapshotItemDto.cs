namespace keymaster.Repositories.RemoteKeys.Dtos;

/// <summary>Én nøgle fra et komplet svar fra KeyController. Kun de felter, servicen ejer.</summary>
public class RemoteKeySnapshotItemDto
{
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
}
