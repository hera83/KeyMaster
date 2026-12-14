using System.ComponentModel.DataAnnotations;

namespace keymaster.Services.KeyController;

/// <summary>
/// Udfaldet af et kald til en KeyController. Fjerne fejl er forventede og klassificeres i stedet for at blive kastet.
/// Navnet gemmes som fejlkode (fx i SyncRuns.ErrorCode), så rækkefølgen kan ændres, men navnene må ikke.
/// </summary>
public enum KeyControllerOutcome
{
    [Display(Name = "Lykkedes")]
    Success,

    [Display(Name = "Ugyldigt input (400)")]
    BadRequest,

    [Display(Name = "Master Key afvist (401)")]
    Unauthorized,

    [Display(Name = "Ingen adgang (403)")]
    Forbidden,

    [Display(Name = "Findes ikke (404)")]
    NotFound,

    [Display(Name = "Konflikt (409)")]
    Conflict,

    [Display(Name = "For mange kald (429)")]
    TooManyRequests,

    [Display(Name = "Fejl på servicen (5xx)")]
    ServerError,

    [Display(Name = "Uventet statuskode")]
    UnexpectedStatus,

    [Display(Name = "Timeout")]
    Timeout,

    [Display(Name = "Forbindelsen mislykkedes")]
    TransportError,

    [Display(Name = "Blokeret af KeyMaster")]
    Blocked,

    [Display(Name = "Ugyldigt svar")]
    InvalidResponse,

    /// <summary>Timeout på opret eller rollover: handlingen kan være udført på servicen. Gentages aldrig automatisk.</summary>
    [Display(Name = "Ukendt udfald")]
    UnknownOutcome
}
