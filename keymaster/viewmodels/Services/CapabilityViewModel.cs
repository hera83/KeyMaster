namespace keymaster.ViewModels.Services;

/// <summary>Én funktion i KeyController-kontrakten, og om den understøttes.</summary>
public class CapabilityViewModel
{
    public string Name { get; set; } = string.Empty;
    public bool Supported { get; set; }
}
