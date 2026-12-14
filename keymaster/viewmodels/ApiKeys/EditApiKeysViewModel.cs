namespace keymaster.ViewModels.ApiKeys;

/// <summary>Redigér nøgle. Servicen kan ikke ændres: en nøgle hører altid til én service.</summary>
public class EditApiKeysViewModel : KeyFormViewModel
{
    public Guid Id { get; set; }

    /// <summary>Servicens UpdatedAt (ticks) for den viste version. Er nøglen ændret siden, gemmes intet.</summary>
    public long ExpectedVersion { get; set; }

    public string ServiceText { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;

    /// <summary>Hvorfor felterne på servicen ikke kan ændres lige nu, eller null. KeyMasters egne felter kan altid gemmes.</summary>
    public string? RemoteBlockedReason { get; set; }
}
