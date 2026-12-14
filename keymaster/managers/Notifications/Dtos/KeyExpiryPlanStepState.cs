using System.ComponentModel.DataAnnotations;

namespace keymaster.Managers.Notifications.Dtos;

public enum KeyExpiryPlanStepState
{
    [Display(Name = "Passeret")]
    Passed,

    [Display(Name = "Aktuelt")]
    Current,

    [Display(Name = "Kommende")]
    Upcoming
}
