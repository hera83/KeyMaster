using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>En hændelses prioritet. Kommer fra reglen. Gemmes som tekst. Rækkefølgen er alvoren, den mest alvorlige først.</summary>
public enum AlarmPriority
{
    [Display(Name = "Kritisk")]
    Critical,

    [Display(Name = "Advarsel")]
    Warning,

    [Display(Name = "Information")]
    Info
}
