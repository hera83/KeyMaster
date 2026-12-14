using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>En linje i en hændelses tidslinje. Gemmes som tekst.</summary>
public enum IncidentEventKind
{
    [Display(Name = "Åbnet")]
    Opened,

    [Display(Name = "Endpoint fejler")]
    EndpointFailed,

    [Display(Name = "Endpoint rask")]
    EndpointRecovered,

    [Display(Name = "Ikke længere overvåget")]
    EndpointNotMonitored,

    [Display(Name = "Opdateret")]
    Updated,

    [Display(Name = "Kvitteret")]
    Acknowledged,

    [Display(Name = "Kommentar")]
    Comment,

    [Display(Name = "Notifikation")]
    Notified,

    [Display(Name = "Eskaleret")]
    Escalated,

    [Display(Name = "Vedligeholdelse")]
    Maintenance,

    [Display(Name = "Løst")]
    Resolved
}
