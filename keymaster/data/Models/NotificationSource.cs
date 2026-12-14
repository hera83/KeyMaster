using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvad en mail i mailkøen kommer fra. Gemmes som tekst.</summary>
public enum NotificationSource
{
    [Display(Name = "Hændelse")]
    Incident,

    [Display(Name = "Nøgleudløb")]
    KeyExpiry,

    [Display(Name = "Testmail")]
    TestMail,

    [Display(Name = "Nøglehændelse")]
    KeyEvent
}
