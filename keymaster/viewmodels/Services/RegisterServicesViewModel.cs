using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Services;

/// <summary>Registrér service. Nøglerne vises aldrig igen og sendes aldrig tilbage til formularen.</summary>
public class RegisterServicesViewModel : ServiceFormViewModel
{
    [Required(ErrorMessage = "Skriv servicens Master Key.")]
    [StringLength(1000, ErrorMessage = "Nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Master Key")]
    public string MasterKey { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Overvågningsnøgle (valgfri)")]
    public string? MonitorKey { get; set; }
}
