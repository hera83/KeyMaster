using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Vurderingen af en katalogændring. Advarsel kan bryde klienter (fjernet, ændret schema eller annotationer). Gemmes som tekst.</summary>
public enum McpChangeSeverity
{
    [Display(Name = "Information")]
    Information,

    [Display(Name = "Advarsel")]
    Warning
}
