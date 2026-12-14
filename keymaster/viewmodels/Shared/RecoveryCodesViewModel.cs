namespace keymaster.ViewModels.Shared;

/// <summary>Nye gendannelseskoder, der vises én gang. Siden sendes med Cache-Control: no-store, og koderne gemmes aldrig.</summary>
public class RecoveryCodesViewModel
{
    public List<string> Codes { get; set; } = [];

    /// <summary>Hvor knappen Fortsæt fører hen.</summary>
    public string ContinueUrl { get; set; } = "/";

    public string ContinueText { get; set; } = "Fortsæt";
}
