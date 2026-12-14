using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>
/// Hvad en kontrol måler. Hver service har højst én kontrol af hver slags. Gemmes som tekst.
/// MCP-kontrollerne kommer i step 11.
/// </summary>
public enum MonitorCheckKind
{
    [Display(Name = "KeyController", Description = "GetAll med Master Key (kun læsning).")]
    KeyController,

    [Display(Name = "REST health", Description = "GET på REST-adressen (health) med den forventede status.")]
    RestHealth,

    [Display(Name = "REST-test med overvågningsnøglen", Description = "GET på en valgfri sti med overvågningsnøglen.")]
    RestSynthetic,

    [Display(Name = "TLS-certifikat", Description = "Certifikatets gyldighed og udløb, læst under en normal, valideret forbindelse.")]
    Tls
}
