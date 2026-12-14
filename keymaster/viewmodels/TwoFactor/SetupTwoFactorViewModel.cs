using System.ComponentModel.DataAnnotations;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.TwoFactor;

/// <summary>Tilmelding fra profilen. Setup fyldes i controlleren, også når en POST fejler.</summary>
public class SetupTwoFactorViewModel
{
    [Required(ErrorMessage = "Skriv koden fra din authenticator-app.")]
    [StringLength(20, ErrorMessage = "Koden er for lang.")]
    [Display(Name = "Kode fra appen")]
    public string Code { get; set; } = string.Empty;

    public TotpSetupViewModel Setup { get; set; } = new();
}
