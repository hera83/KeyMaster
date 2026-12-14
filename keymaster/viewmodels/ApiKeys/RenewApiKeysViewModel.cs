using System.ComponentModel.DataAnnotations;

namespace keymaster.ViewModels.ApiKeys;

/// <summary>Forny udløb. Ændrer udløbet for både REST og MCP.</summary>
public class RenewApiKeysViewModel
{
    public Guid Id { get; set; }
    public long ExpectedVersion { get; set; }
    public string KeyName { get; set; } = string.Empty;
    public string ServiceText { get; set; } = string.Empty;
    public string CurrentExpiryText { get; set; } = string.Empty;
    public string MinDate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vælg en ny udløbsdato.")]
    [DataType(DataType.Date)]
    [Display(Name = "Ny udløbsdato")]
    public DateOnly? ValidThrough { get; set; }
}
