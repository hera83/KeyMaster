using System.ComponentModel.DataAnnotations;

namespace keymaster.Data.Models;

/// <summary>Hvilken template servicen er bygget efter. Bestemmer, hvordan URL'erne udfyldes ud fra base-URL'en. Gemmes som tekst.</summary>
public enum ServiceProjectType
{
    [Display(Name = "API", Description = "KeyController på /Keys og health på /Health/Get.")]
    Api,

    [Display(Name = "Kombineret", Description = "Websider og et API under /api.")]
    Combined,

    [Display(Name = "API + MCP", Description = "API under /api og MCP-server på /mcp.")]
    ApiMcp,

    [Display(Name = "Andet", Description = "URL'erne skrives i hånden.")]
    Other
}
