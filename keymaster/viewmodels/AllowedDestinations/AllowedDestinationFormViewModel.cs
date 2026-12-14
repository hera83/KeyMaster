using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;
using keymaster.Infrastructure.Outbound;

namespace keymaster.ViewModels.AllowedDestinations;

/// <summary>Felterne i formularerne Tilføj og Ret (fælles for Create og Edit).</summary>
public abstract class AllowedDestinationFormViewModel
{
    [Required(ErrorMessage = "Skriv et værtsnavn, en IP-adresse eller et net.")]
    [StringLength(300, ErrorMessage = "Værten må højst være {1} tegn.")]
    [DestinationPattern]
    [Display(Name = "Vært, IP-adresse eller net")]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535, ErrorMessage = "Porten skal være mellem 1 og 65535.")]
    [Display(Name = "Port")]
    public int? Port { get; set; }

    [EnumDataType(typeof(OutboundPurpose), ErrorMessage = "Vælg et formål.")]
    [Display(Name = "Formål")]
    public OutboundPurpose? Purpose { get; set; }

    [Display(Name = "Tillad http (ukrypteret)")]
    public bool AllowHttp { get; set; }

    [StringLength(500, ErrorMessage = "Beskrivelsen må højst være {1} tegn.")]
    [Display(Name = "Beskrivelse")]
    public string? Description { get; set; }
}
