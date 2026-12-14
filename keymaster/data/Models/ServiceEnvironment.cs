using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Miljøet, en service kører i. Fast liste i v1. Gemmes som tekst (enum-navnet). Rækkefølgen er visningsrækkefølgen.</summary>
public enum ServiceEnvironment
{
    [Display(Name = "Produktion")]
    Production,

    [Display(Name = "Test")]
    Test,

    [Display(Name = "Udvikling")]
    Development,

    [Display(Name = "Homelab")]
    Homelab
}
