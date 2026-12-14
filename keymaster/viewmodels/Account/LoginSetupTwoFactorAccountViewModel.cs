using System.ComponentModel.DataAnnotations;
using keymaster.ViewModels.Shared;

namespace keymaster.ViewModels.Account;

/// <summary>Tvungen tilmelding under login. Setup fyldes i controlleren, også når en POST fejler.</summary>
public class LoginSetupTwoFactorAccountViewModel
{
    [Required(ErrorMessage = "Skriv koden fra din authenticator-app.")]
    [StringLength(20, ErrorMessage = "Koden er for lang.")]
    [Display(Name = "Kode fra appen")]
    public string Code { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }

    public TotpSetupViewModel Setup { get; set; } = new();
}
