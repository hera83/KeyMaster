using System.ComponentModel.DataAnnotations;
using keymaster.Data.Models;
using keymaster.Infrastructure.Outbound;

namespace keymaster.ViewModels.AllowedDestinations;

public class TestAllowedDestinationsViewModel
{
    [Required(ErrorMessage = "Skriv adressen, der skal testes.")]
    [StringLength(2000, ErrorMessage = "Adressen må højst være {1} tegn.")]
    [OutboundUrl]
    [Display(Name = "Adresse")]
    public string Url { get; set; } = string.Empty;

    [EnumDataType(typeof(OutboundPurpose), ErrorMessage = "Vælg et formål.")]
    [Display(Name = "Formål")]
    public OutboundPurpose Purpose { get; set; } = OutboundPurpose.Monitor;

    /// <summary>Resultatet af testen, eller null, før der er testet.</summary>
    public OutboundProbeResult? Result { get; set; }
}
