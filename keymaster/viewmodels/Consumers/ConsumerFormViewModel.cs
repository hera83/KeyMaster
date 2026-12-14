using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;

namespace keymaster.ViewModels.Consumers;

/// <summary>Felterne i Tilføj og Redigér forbruger.</summary>
public class ConsumerFormViewModel
{
    [Required(ErrorMessage = "Skriv forbrugerens navn.")]
    [StringLength(200, ErrorMessage = "Navnet må højst være {1} tegn.")]
    [Display(Name = "Navn")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg en type.")]
    [Display(Name = "Type")]
    public ConsumerType? Type { get; set; } = ConsumerType.Application;

    [StringLength(200, ErrorMessage = "Den ansvarlige må højst være {1} tegn.")]
    [Display(Name = "Ansvarlig")]
    public string? OwnerName { get; set; }

    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mailadresse.")]
    [StringLength(254, ErrorMessage = "E-mailadressen må højst være {1} tegn.")]
    [Display(Name = "E-mail")]
    public string? PrimaryEmail { get; set; }

    [EmailAddress(ErrorMessage = "Skriv en gyldig e-mailadresse.")]
    [StringLength(254, ErrorMessage = "E-mailadressen må højst være {1} tegn.")]
    [Display(Name = "Sekundær e-mail")]
    public string? SecondaryEmail { get; set; }

    [StringLength(1000, ErrorMessage = "Formålet må højst være {1} tegn.")]
    [Display(Name = "Formål")]
    public string? Purpose { get; set; }

    [StringLength(2000, ErrorMessage = "Noterne må højst være {1} tegn.")]
    [Display(Name = "Noter")]
    public string? Notes { get; set; }
}
