using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>
/// Brugerens rolle. Gemmes som tekst (enum-navnet) i Users.Role og bruges som rolle-claim.
/// Rækkefølgen er visningsrækkefølgen i dropdowns.
/// </summary>
public enum UserRole
{
    [Display(Name = "Læseadgang", Description = "Kan se status og metadata.")]
    ReadOnly,

    [Display(Name = "Drift", Description = "Overvågning, hændelser, vedligeholdelse og genforsøg af mails. Kan ikke ændre nøgler.")]
    Operations,

    [Display(Name = "API-administrator", Description = "Nøgler, forbrugere og nøglernes mailregler. Kan aldrig se eller ændre Master Keys.")]
    ApiAdministrator,

    [Display(Name = "Administrator", Description = "Alt: brugere, indstillinger, SMTP, services, Master Keys og revisionslog.")]
    Administrator
}
