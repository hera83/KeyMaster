using keymaster.Services.KeyController;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>
/// Engangsvisningen efter Opret eller Rotér. Nøglen bliver i en KeySecret, indtil viewet skriver den én gang.
/// Er den vist eller udløbet, er Secret null.
/// </summary>
public class IssuedApiKeysViewModel
{
    public KeySecret? Secret { get; set; }
    public Guid? KeyId { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string ServiceText { get; set; } = string.Empty;
    public bool IsRotation { get; set; }
}
