using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad startede en synkronisering. Gemmes som tekst.</summary>
public enum SyncTrigger
{
    [Display(Name = "Planlagt")]
    Scheduled,

    [Display(Name = "Manuel")]
    Manual,

    [Display(Name = "Aktivering")]
    Activation
}
