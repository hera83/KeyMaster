using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Udfaldet af en synkronisering. Gemmes som tekst.</summary>
public enum SyncRunOutcome
{
    [Display(Name = "I gang")]
    Running,

    [Display(Name = "Lykkedes")]
    Succeeded,

    [Display(Name = "Fejlede")]
    Failed
}
