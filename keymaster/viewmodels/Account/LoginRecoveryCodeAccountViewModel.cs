using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Account;

public class LoginRecoveryCodeAccountViewModel
{
    [Required(ErrorMessage = "Skriv en af dine gendannelseskoder.")]
    [StringLength(40, ErrorMessage = "Koden er for lang.")]
    [Display(Name = "Gendannelseskode")]
    public string RecoveryCode { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}
