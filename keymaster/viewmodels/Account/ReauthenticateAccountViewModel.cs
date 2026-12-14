using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Account;

public class ReauthenticateAccountViewModel
{
    [Required(ErrorMessage = "Skriv din adgangskode.")]
    [DataType(DataType.Password)]
    [Display(Name = "Adgangskode")]
    public string Password { get; set; } = string.Empty;

    [StringLength(40, ErrorMessage = "Koden er for lang.")]
    [Display(Name = "Kode fra appen eller en gendannelseskode")]
    public string? Code { get; set; }

    public string? ReturnUrl { get; set; }

    /// <summary>Kom brugeren fra en handling (POST), der skal gentages bagefter?</summary>
    public bool Repeat { get; set; }

    /// <summary>Har brugeren totrinsbekræftelse, så koden skal med? Fyldes i controlleren.</summary>
    public bool CodeRequired { get; set; }

    /// <summary>Hvor længe en genbekræftelse gælder (Security:ReauthenticationMinutes). Fyldes i controlleren.</summary>
    public int Minutes { get; set; }
}
