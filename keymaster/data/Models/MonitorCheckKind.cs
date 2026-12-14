using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>
/// Hvad en kontrol måler. Hver service har højst én kontrol af hver slags. Gemmes som tekst, så navnene må ikke ændres.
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
    Tls,

    [Display(Name = "MCP-protokol", Description = "Forbinder som MCP-klient med overvågningsnøglen, og forhandler protokolversion og capabilities.")]
    McpProtocol,

    [Display(Name = "MCP-katalog", Description = "Henter alle tools, prompts og resources og sammenligner med det forrige komplette katalog.")]
    McpDiscovery,

    [Display(Name = "MCP-tool-test", Description = "Kalder de tools, en administrator har godkendt, med de godkendte argumenter.")]
    McpToolTest
}
