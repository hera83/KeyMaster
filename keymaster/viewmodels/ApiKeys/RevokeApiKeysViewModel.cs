using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>Tilbagekald nøgle: sletter den permanent på servicen. Nøglens navn skal skrives for at bekræfte.</summary>
public class RevokeApiKeysViewModel : KeyConfirmationViewModel
{
    [Required(ErrorMessage = "Skriv nøglens navn for at bekræfte.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Skriv nøglens navn for at bekræfte")]
    public string ConfirmName { get; set; } = string.Empty;
}
