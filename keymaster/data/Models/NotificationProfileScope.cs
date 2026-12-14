using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad en mailregel gælder for. Gemmes som tekst.</summary>
public enum NotificationProfileScope
{
    [Display(Name = "Alle nøgler")]
    Global,

    [Display(Name = "Service")]
    Service,

    [Display(Name = "Nøgle")]
    Key
}
