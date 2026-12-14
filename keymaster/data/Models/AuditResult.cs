using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Udfaldet af en handling i revisionsloggen. Gemmes som tekst.</summary>
public enum AuditResult
{
    [Display(Name = "Lykkedes")]
    Success,

    [Display(Name = "Mislykkedes")]
    Failure,

    [Display(Name = "Afvist")]
    Denied,

    [Display(Name = "Ukendt")]
    Unknown
}
