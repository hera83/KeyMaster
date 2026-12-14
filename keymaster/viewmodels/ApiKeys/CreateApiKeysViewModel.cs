using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>Opret fælles API-nøgle. Nøglen gælder for servicen, ikke særskilt for REST og MCP.</summary>
public class CreateApiKeysViewModel : KeyFormViewModel
{
    [Required(ErrorMessage = "Vælg en service.")]
    [Display(Name = "Service")]
    public Guid? ServiceId { get; set; }

    /// <summary>Services, brugeren har adgang til. Kun aktive kan vælges.</summary>
    public List<OptionViewModel> ServiceOptions { get; set; } = [];

    /// <summary>Formularen er åbnet fra servicens fane, så Annullér sender tilbage dertil.</summary>
    public bool FromService { get; set; }
}
