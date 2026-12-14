using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.Services;

/// <summary>Arkivér service: viser, hvad der hører til servicen, og kræver en begrundelse.</summary>
public class ArchiveServicesViewModel
{
    public ServiceHeaderViewModel Header { get; set; } = new();
    public List<ServiceKeyViewModel> Keys { get; set; } = [];

    [Required(ErrorMessage = "Skriv en begrundelse.")]
    [StringLength(1000, MinimumLength = 3, ErrorMessage = "Begrundelsen skal være mellem {2} og {1} tegn.")]
    [Display(Name = "Begrundelse")]
    public string Reason { get; set; } = string.Empty;
}
