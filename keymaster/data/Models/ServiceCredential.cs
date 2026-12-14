namespace keymaster.Data.Models;

/// <summary>En nøgle, KeyMaster bruger mod servicen. Værdien ligger i secret store, og her står kun dens id.</summary>
public class ServiceCredential : EntityBase
{
    public Guid ServiceId { get; set; }
    public Service? Service { get; set; }
    public ServiceCredentialPurpose Purpose { get; set; }
    public Guid SecretId { get; set; }

    /// <summary>Seneste vellykkede test af nøglen mod servicen (step 08).</summary>
    public DateTime? LastValidatedAt { get; set; }

    /// <summary>Seneste gang værdien blev skiftet i KeyMaster.</summary>
    public DateTime? RotatedAt { get; set; }
}
