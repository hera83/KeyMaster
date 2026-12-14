namespace keymaster.Repositories.KeyMetadataEntries.Dtos;

/// <summary>De lokale felter, brugeren retter på en nøgle.</summary>
public class SaveKeyMetadataDto
{
    public Guid? ConsumerId { get; set; }
    public string? OwnerEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Notes { get; set; }
}
