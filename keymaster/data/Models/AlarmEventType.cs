using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Typen af en alarm. Hver type har sin egen regel (AlarmRule) og sin egen hændelse pr. service. Gemmes som tekst.</summary>
public enum AlarmEventType
{
    [Display(Name = "Endpoint nede", Description = "KeyController, REST eller MCP fejler det antal målinger i træk, reglen kræver. Samtidige fejl på samme service samles i én hændelse.")]
    EndpointDown,

    [Display(Name = "Master Key afvist", Description = "KeyController afviser Master Key (401 eller 403) det antal målinger i træk, reglen kræver.")]
    MasterKeyRejected,

    [Display(Name = "TLS-certifikat udløber", Description = "Certifikatet udløber inden for reglens antal dage, er udløbet eller er ugyldigt.")]
    CertificateExpiring,

    [Display(Name = "MCP-katalog ændret", Description = "Et nyt komplet MCP-katalog har ændringer med alvoren Advarsel (fjernet eller ændret skema).")]
    McpCatalogChanged,

    [Display(Name = "Synkronisering fejler", Description = "Synkroniseringen af nøgler fra KeyController fejler det antal gange i træk, reglen kræver.")]
    SyncFailing,

    [Display(Name = "Overvågningen kører ikke", Description = "Overvågningens baggrundsjob har ikke givet hjerteslag i 90 sekunder.")]
    MonitoringNotRunning
}
