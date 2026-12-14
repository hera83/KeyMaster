using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Services;

/// <summary>Skift Master Key. Den nye værdi krypteres i secret store og vises aldrig igen.</summary>
public class MasterKeyServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public DateTime? RotatedAt { get; set; }
    public DateTime? LastValidatedAt { get; set; }

    [Required(ErrorMessage = "Skriv den nye Master Key.")]
    [StringLength(1000, ErrorMessage = "Nøglen må højst være {1} tegn.")]
    [DataType(DataType.Password)]
    [Display(Name = "Ny Master Key")]
    public string MasterKey { get; set; } = string.Empty;
}
