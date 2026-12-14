using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>
/// Felterne på en nøgle i Opret og Redigér. Navn, ansvarlig, formål og udløb gemmes på servicen.
/// Forbruger, e-mails og noter er kun KeyMasters egne.
/// </summary>
public class KeyFormViewModel
{
    [Required(ErrorMessage = "Skriv nøglens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Nøglens navn")]
    public string Name { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "Den ansvarlige må højst være {1} tegn.")]
    [Display(Name = "Ansvarlig")]
    public string? OwnerName { get; set; }

    [StringLength(1000, ErrorMessage = "Formålet må højst være {1} tegn.")]
    [Display(Name = "Formål")]
    public string? Purpose { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Udløbsdato (valgfri)")]
    public DateOnly? ValidThrough { get; set; }

    [Display(Name = "Forbruger")]
    public Guid? ConsumerId { get; set; }

    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mailadresse.")]
    [StringLength(254, ErrorMessage = "E-mailadressen må højst være {1} tegn.")]
    [Display(Name = "E-mail")]
    public string? OwnerEmail { get; set; }

    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mailadresse.")]
    [StringLength(254, ErrorMessage = "E-mailadressen må højst være {1} tegn.")]
    [Display(Name = "Sekundær e-mail")]
    public string? SecondaryEmail { get; set; }

    [StringLength(2000, ErrorMessage = "Noterne må højst være {1} tegn.")]
    [Display(Name = "Noter")]
    public string? Notes { get; set; }

    /// <summary>Forbrugerne til valglisten. Fyldes i controlleren.</summary>
    public List<OptionViewModel> ConsumerOptions { get; set; } = [];

    /// <summary>Den første dato, der kan vælges: i dag (nøglen er gyldig til og med datoen).</summary>
    public string MinDate { get; set; } = string.Empty;
}
