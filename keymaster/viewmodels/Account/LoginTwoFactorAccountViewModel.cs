using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Account;

public class LoginTwoFactorAccountViewModel
{
    [Required(ErrorMessage = "Skriv koden fra din authenticator-app.")]
    [StringLength(20, ErrorMessage = "Koden er for lang.")]
    [Display(Name = "Kode")]
    public string Code { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
