using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>En hændelses status. Gemmes som tekst. Kun overvågningen kan løse en hændelse: kvittering ændrer ikke status på endpoints.</summary>
public enum IncidentStatus
{
    [Display(Name = "Åben", Description = "Fejlen er bekræftet og ikke kvitteret.")]
    Open,

    [Display(Name = "Kvitteret", Description = "Drift har taget hændelsen. Stopper eskalering, men endpoints fejler stadig.")]
    Acknowledged,

    [Display(Name = "Løst", Description = "Overvågningen har bekræftet, at alle berørte endpoints er raske igen.")]
    Resolved
}
