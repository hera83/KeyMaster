using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>Fælles for Rotér og Tilbagekald: viser nøglen og konsekvensen og kræver begrundelse og bekræftelse.</summary>
public class KeyConfirmationViewModel
{
    public Guid Id { get; set; }
    public long ExpectedVersion { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string KeyPreview { get; set; } = string.Empty;
    public string ServiceText { get; set; } = string.Empty;
    public string? ConsumerName { get; set; }
    public string StatusText { get; set; } = string.Empty;
    public string StatusTone { get; set; } = "gray";
    public bool IsSystemKey { get; set; }

    [Required(ErrorMessage = "Skriv en begrundelse.")]
    [StringLength(1000, MinimumLength = 3, ErrorMessage = "Begrundelsen skal være mellem {2} og {1} tegn.")]
    [Display(Name = "Begrundelse")]
    public string Reason { get; set; } = string.Empty;

    [Range(typeof(bool), "true", "true", ErrorMessage = "Bekræft, at du har kontrolleret de afhængige integrationer.")]
    [Display(Name = "Jeg har kontrolleret, at REST- og MCP-integrationerne kan håndtere ændringen")]
    public bool Confirmed { get; set; }
}
