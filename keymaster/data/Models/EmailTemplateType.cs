using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>E-mailskabelonerne. Der er én skabelon pr. type (seedes af EmailTemplateSeeder). Gemmes som tekst.</summary>
public enum EmailTemplateType
{
    [Display(Name = "Hændelse åbnet", Description = "En alarm er åbnet, fx når en service er offline, eller MCP-kataloget er ændret.")]
    IncidentOpened,

    [Display(Name = "Hændelse eskaleret", Description = "En hændelse er ikke kvitteret inden for reglens tid.")]
    IncidentEscalated,

    [Display(Name = "Hændelse løst", Description = "Servicen er rask igen, og hændelsen er lukket.")]
    IncidentResolved,

    [Display(Name = "Nøgle udløber snart", Description = "En API-nøgle udløber inden for den valgte frist.")]
    KeyExpiring,

    [Display(Name = "Nøgle er udløbet", Description = "En API-nøgle er udløbet.")]
    KeyExpired,

    [Display(Name = "Testmail", Description = "Sendes fra siden Send testmail for at afprøve SMTP-forbindelsen.")]
    TestMail,

    [Display(Name = "Nøgle fornyet", Description = "En API-nøgle er fornyet i KeyMaster (kun når mailreglen sender ved fornyelse).")]
    KeyRenewed,

    [Display(Name = "Nøgle tilbagekaldt", Description = "En API-nøgle er tilbagekaldt i KeyMaster (kun når mailreglen sender ved tilbagekaldelse).")]
    KeyRevoked
}
