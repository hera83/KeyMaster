using keymaster.Data.Models;

namespace keymaster.Repositories.KeyMetadataEntries.Dtos;

/// <summary>KeyMasters egne oplysninger om en nøgle. Indeholder aldrig nøglens værdi.</summary>
public class KeyMetadataEntryDto
{
    public Guid Id { get; set; }
    public Guid ServiceId { get; set; }
    public Guid? RemoteKeyId { get; set; }
    public Guid? ConsumerId { get; set; }
    public string? ConsumerName { get; set; }
    public string? OwnerEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Notes { get; set; }
    public bool IsSystemKey { get; set; }
    public KeyPendingOperation? PendingOperation { get; set; }
    public string? PendingName { get; set; }
    public DateTime? PendingSince { get; set; }
    public string? OutcomeNote { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
