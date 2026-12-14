using keymaster.Repositories.KeyMetadataEntries.Dtos;
using keymaster.Repositories.RemoteKeys.Dtos;
using keymaster.Repositories.Services.Dtos;
using keymaster.Services.KeyController;

namespace keymaster.Managers.Keys.Dtos;

/// <summary>Én nøgle med servicen, KeyMasters egne oplysninger, status og de handlinger, der kan bruges lige nu.</summary>
public class KeyDetailsDto
{
    public RemoteKeyDto Key { get; set; } = new();
    public ServiceDto Service { get; set; } = new();
    public KeyMetadataEntryDto? Metadata { get; set; }
    public KeyStatus Status { get; set; }

    /// <summary>Servicens kontrakt, eller null, hvis KeyMaster ikke kender den.</summary>
    public KeyControllerContract? Contract { get; set; }

    /// <summary>Hvorfor nøglen ikke kan ændres på servicen lige nu, eller null, hvis den kan.</summary>
    public string? BlockedReason { get; set; }

    public bool Supports(KeyControllerCapability capability) => BlockedReason is null && Contract?.Supports(capability) == true;
}
