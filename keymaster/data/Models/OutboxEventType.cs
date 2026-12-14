using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Typen af en hændelse i outboxen. Gemmes som tekst.</summary>
public enum OutboxEventType
{
    [Display(Name = "Hændelse åbnet")]
    IncidentOpened,

    [Display(Name = "Hændelse eskaleret")]
    IncidentEscalated,

    [Display(Name = "Hændelse løst")]
    IncidentResolved,

    [Display(Name = "Nøgle fornyet")]
    KeyRenewed,

    [Display(Name = "Nøgle tilbagekaldt")]
    KeyRevoked
}
