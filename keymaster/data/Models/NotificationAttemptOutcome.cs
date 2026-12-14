using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Udfaldet af ét forsøg på at sende en mail. Gemmes som tekst.</summary>
public enum NotificationAttemptOutcome
{
    [Display(Name = "Sendt")]
    Sent,

    [Display(Name = "Midlertidig fejl")]
    TransientFailure,

    [Display(Name = "Permanent fejl")]
    PermanentFailure
}
