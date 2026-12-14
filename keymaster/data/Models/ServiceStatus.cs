using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Servicens livscyklus. Kun Aktiv overvåges og synkroniseres. Gemmes som tekst.</summary>
public enum ServiceStatus
{
    [Display(Name = "Kladde", Description = "Registreret, men Master Key er ikke testet endnu. Overvåges ikke.")]
    Draft,

    [Display(Name = "Aktiv", Description = "Master Key er testet. Overvåges og synkroniseres.")]
    Active,

    [Display(Name = "Pauset", Description = "Midlertidigt stoppet. Overvåges og synkroniseres ikke.")]
    Paused,

    [Display(Name = "Arkiveret", Description = "Ikke i brug. Data og historik er bevaret.")]
    Archived
}
